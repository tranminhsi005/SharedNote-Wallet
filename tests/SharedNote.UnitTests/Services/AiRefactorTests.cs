using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Application.Services.Ai;
using SharedNote.Infrastructure.Services;

namespace SharedNote.UnitTests.Services;

public sealed class AiRefactorTests
{
    [Fact]
    public async Task VoiceDraft_DeleteTranscript_ShortCircuitsWithoutHttpCall()
    {
        var handler = new QueuedHttpHandler();
        var service = CreateVoiceDraftService(handler, apiKey: "fake-key");

        var result = await service.ParseAsync(new VoiceDraftRequest { Transcript = "xóa ghi chú đi học" });

        Assert.Equal("unsupported", result.Intent);
        Assert.Equal("fallback", result.Source);
        Assert.Equal(VoiceDraftFallbackParser.UnsupportedActionMessage, result.Summary);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task VoiceDraft_GeminiReturnsUnsupported_UsesGeminiSource()
    {
        var handler = new QueuedHttpHandler(
            JsonCandidate("{\"intent\":\"unsupported\",\"summary\":\"custom\"}"));
        var service = CreateVoiceDraftService(handler, apiKey: "fake-key");

        var result = await service.ParseAsync(new VoiceDraftRequest { Transcript = "hủy quyền ví nhóm" });

        Assert.Equal("unsupported", result.Intent);
        Assert.Equal("gemini", result.Source);
        Assert.Equal(VoiceDraftFallbackParser.UnsupportedActionMessage, result.Summary);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task VoiceDraft_GeminiReturnsFencedOpenWallet_StripsFencesAndResolvesContext()
    {
        var walletId = Guid.NewGuid();
        var fenced = "```json\n{\"intent\":\"open_wallet\",\"summary\":\"Mở ví\",\"draft\":{\"targetName\":\"7/12\"}}\n```";
        var handler = new QueuedHttpHandler(JsonCandidate(fenced));
        var service = CreateVoiceDraftService(handler, apiKey: "fake-key");

        var result = await service.ParseAsync(new VoiceDraftRequest
        {
            Transcript = "mở ví 7/12",
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví 7/12", CanManage = true }]
        });

        Assert.Equal("open_wallet", result.Intent);
        Assert.Equal("gemini", result.Source);
        Assert.Equal(walletId, result.Draft.TargetId);
        Assert.Equal("Ví 7/12", result.Draft.TargetName);
    }

    [Fact]
    public async Task VoiceDraft_GeminiHttp500_FallsBackWithWarningNotice()
    {
        var handler = new QueuedHttpHandler((HttpStatusCode.InternalServerError, "{}"));
        var service = CreateVoiceDraftService(handler, apiKey: "fake-key");

        var result = await service.ParseAsync(new VoiceDraftRequest { Transcript = "tạo ghi chú Kiểm thử" });

        Assert.Equal("create_note", result.Intent);
        Assert.Equal("fallback", result.Source);
        Assert.Contains(result.Warnings, w => w.Contains("Không kết nối được Gemini AI"));
    }

    [Fact]
    public async Task ShAgent_MultiRoundSetTodosCompletion_CallsToolAndReturnsFinalReply()
    {
        var noteId = Guid.NewGuid();
        var todoId = Guid.NewGuid();
        var stubData = new StubShAgentDataService
        {
            CompletionResult = new ShAgentTodoCompletionResult
            {
                IsCompleted = true,
                UpdatedTodos =
                [
                    new ShAgentTodoCompletionItem
                    {
                        Id = todoId,
                        NoteId = noteId,
                        NoteTitle = "Đi chợ",
                        Title = "Mua sữa",
                        IsCompleted = true
                    }
                ]
            }
        };

        var round1 = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        role = "model",
                        parts = new[]
                        {
                            new
                            {
                                functionCall = new
                                {
                                    name = "set_todos_completion",
                                    args = new { todoIds = new[] { todoId.ToString() }, isCompleted = true }
                                }
                            }
                        }
                    }
                }
            }
        });
        var round2 = JsonCandidate("Mình đã đánh dấu hoàn thành **Mua sữa** rồi nhé!");
        var handler = new QueuedHttpHandler(
            (HttpStatusCode.OK, round1),
            round2);
        var service = CreateShAgentService(stubData, handler, apiKey: "fake-key");

        var response = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "đánh dấu mua sữa xong" });

        Assert.Equal("gemini", response.Source);
        Assert.Equal("toggle_todo", response.Action.Intent);
        Assert.Equal("highlight", response.Action.Type);
        Assert.Equal($"/notes/{noteId}", response.Action.NavigatePath);
        Assert.Equal("Đi chợ", response.Action.Draft?.TargetName);
        Assert.Equal("Mua sữa", response.Action.TargetLabel);
        Assert.Contains("set_todos_completion", response.ToolsUsed);
        Assert.Contains("Mua sữa", response.Reply);
    }

    [Fact]
    public async Task ShAgent_PrepareUiActionToggleTodo_UsesExtractedTargetsAndCompletes()
    {
        var noteId = Guid.NewGuid();
        var todoId = Guid.NewGuid();
        var stubData = new StubShAgentDataService
        {
            CompletionResult = new ShAgentTodoCompletionResult
            {
                IsCompleted = false,
                UpdatedTodos =
                [
                    new ShAgentTodoCompletionItem
                    {
                        Id = todoId,
                        NoteId = noteId,
                        NoteTitle = "Học tập",
                        Title = "Làm slide",
                        IsCompleted = false
                    }
                ]
            }
        };

        var round1 = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        role = "model",
                        parts = new[]
                        {
                            new
                            {
                                functionCall = new
                                {
                                    name = "prepare_ui_action",
                                    args = new
                                    {
                                        intent = "toggle_todo",
                                        draft = new
                                        {
                                            todoTitle = "Làm slide",
                                            todoTitles = new[] { "Làm slide", "làm slide" },
                                            todoCompleteAction = false
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        });
        var round2 = JsonCandidate("Mình đã bỏ đánh dấu **Làm slide** rồi nhé!");
        var handler = new QueuedHttpHandler(
            (HttpStatusCode.OK, round1),
            round2);
        var service = CreateShAgentService(stubData, handler, apiKey: "fake-key");

        var response = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "bỏ đánh dấu làm slide" });

        Assert.Equal(1, stubData.CompletionCalls);
        Assert.Single(stubData.LastTitles!);
        Assert.Equal("toggle_todo", response.Action.Intent);
        Assert.Equal($"/notes/{noteId}", response.Action.NavigatePath);
        Assert.False(response.Action.Draft?.TodoCompleteAction);
    }

    [Theory]
    [InlineData("trong thùng rác có gì", "list_trash_notes")]
    [InlineData("liệt kê thông báo chưa đọc", "list_notifications")]
    [InlineData("xem hồ sơ của tôi", "get_my_profile")]
    public async Task ShAgent_OfflineReadTools_DispatchThroughSharedHelper(string message, string expectedTool)
    {
        var stubData = new StubShAgentDataService
        {
            ReadToolHandler = (tool, _) => tool switch
            {
                "list_trash_notes" => new { totalCount = 0, items = Array.Empty<object>() },
                "list_notifications" => new { totalCount = 1, unreadCount = 1, items = new[] { new { Title = "A", Message = "B", IsRead = false } } },
                "get_my_profile" => new { Username = "user1", FullName = "Nguyễn A" },
                _ => new { }
            }
        };
        var service = CreateShAgentService(stubData, new QueuedHttpHandler(), apiKey: "SET_VIA_ENV");

        var response = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = message });

        Assert.Equal("fallback", response.Source);
        Assert.Contains(expectedTool, response.ToolsUsed);
        Assert.Equal(expectedTool, stubData.LastToolName);
    }

    [Fact]
    public void Parser_ExtractUpdateProfile_ValidAndInvalidNumericDob()
    {
        var validDraft = new VoiceDraftPayload();
        VoiceDraftFallbackParser.ExtractUpdateProfile("ngày sinh 15/08/2002", validDraft);
        Assert.Equal("2002-08-15", validDraft.ProfileDateOfBirth);

        var invalidDraft = new VoiceDraftPayload();
        VoiceDraftFallbackParser.ExtractUpdateProfile("ngày sinh 31/02/2002", invalidDraft);
        Assert.Null(invalidDraft.ProfileDateOfBirth);
    }

    [Fact]
    public void Parser_ResolveTargetFromContext_TokenMatchAndAmbiguityWarning()
    {
        var w1 = Guid.NewGuid();
        var w2 = Guid.NewGuid();
        var items = new List<VoiceDraftTargetItem>
        {
            new() { Id = w1, Name = "Quỹ ăn uống tháng 12", CanManage = true },
            new() { Id = w2, Name = "Quỹ ăn uống tuần 1", CanManage = true }
        };

        var warnings = new List<string>();
        var ambiguous = new VoiceDraftPayload { TargetName = "quỹ tháng" };
        VoiceDraftFallbackParser.ResolveTargetFromContext("wallet", ambiguous, null, items, warnings);
        Assert.Equal(w1, ambiguous.TargetId);
        Assert.Empty(warnings);

        var multiDraft = new VoiceDraftPayload { TargetName = "ăn uống" };
        VoiceDraftFallbackParser.ResolveTargetFromContext("wallet", multiDraft, null, items, warnings);
        Assert.Null(multiDraft.TargetId);
        Assert.Contains(warnings, w => w.Contains("Tìm thấy 2 mục khớp \"ăn uống\""));
    }

    [Theory]
    [InlineData("open_wallet", null, "Không tìm thấy ví phù hợp.")]
    [InlineData("open_wallet", "A", "Không tìm thấy ví \"A\".")]
    [InlineData("open_note", null, "Không tìm thấy ghi chú phù hợp.")]
    [InlineData("open_note", "B", "Không tìm thấy ghi chú \"B\".")]
    [InlineData("open_todo", null, "Không tìm thấy công việc phù hợp.")]
    [InlineData("open_todo", "C", "Không tìm thấy công việc \"C\".")]
    [InlineData("find_transaction", null, "Không tìm thấy giao dịch phù hợp.")]
    [InlineData("find_transaction", "D", "Không tìm thấy giao dịch \"D\".")]
    [InlineData("restore_note", null, "Không tìm thấy ghi chú trong thùng rác.")]
    [InlineData("restore_note", "E", "Không tìm thấy ghi chú \"E\" trong thùng rác.")]
    [InlineData("pin_note", null, "Không tìm thấy ghi chú để ghim.")]
    [InlineData("pin_note", "F", "Không tìm thấy ghi chú \"F\".")]
    public void Parser_BuildSummary_NotFoundMessagesUnchanged(string intent, string? query, string expected)
    {
        var draft = new VoiceDraftPayload
        {
            TargetName = intent is "open_wallet" or "open_note" or "restore_note" or "pin_note" ? query : null,
            SearchQuery = query
        };

        Assert.Equal(expected, VoiceDraftFallbackParser.BuildSummary(intent, draft));
    }

    private static (HttpStatusCode Status, string Body) JsonCandidate(string text) =>
        (HttpStatusCode.OK, JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new { content = new { role = "model", parts = new[] { new { text } } } }
            }
        }));

    private static GeminiVoiceDraftService CreateVoiceDraftService(HttpMessageHandler handler, string apiKey)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AI:ApiKey"] = apiKey,
                ["AI:Model"] = "gemini-2.5-flash"
            })
            .Build();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://generativelanguage.googleapis.com/") };
        return new GeminiVoiceDraftService(http, config, NullLogger<GeminiVoiceDraftService>.Instance);
    }

    private static GeminiShAgentService CreateShAgentService(
        IShAgentDataService dataService,
        HttpMessageHandler handler,
        string apiKey)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AI:ApiKey"] = apiKey,
                ["AI:Model"] = "gemini-2.5-flash"
            })
            .Build();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://generativelanguage.googleapis.com/") };
        return new GeminiShAgentService(http, config, dataService, NullLogger<GeminiShAgentService>.Instance);
    }

    private sealed class QueuedHttpHandler(params (HttpStatusCode Status, string Body)[] responses) : HttpMessageHandler
    {
        private readonly Queue<(HttpStatusCode Status, string Body)> _queue = new(responses);
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            var (status, body) = _queue.Count > 0
                ? _queue.Dequeue()
                : (HttpStatusCode.ServiceUnavailable, "{}");

            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class StubShAgentDataService : IShAgentDataService
    {
        public int CompletionCalls { get; private set; }
        public IReadOnlyList<string>? LastTitles { get; private set; }
        public string? LastToolName { get; private set; }
        public ShAgentTodoCompletionResult CompletionResult { get; init; } = new();
        public Func<string, JsonElement, object>? ReadToolHandler { get; init; }

        public Task<object> GetPageSnapshotAsync(Guid currentUserId, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult<object>(new { });

        public Task<object> ExecuteReadToolAsync(Guid currentUserId, string toolName, JsonElement args, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
        {
            LastToolName = toolName;
            return Task.FromResult(ReadToolHandler is not null ? ReadToolHandler(toolName, args) : new { });
        }

        public Task<VoiceDraftRequest> BuildScopedVoiceDraftContextAsync(Guid currentUserId, string transcript, ShAgentPageContext? pageContext, string? clientNowIso, CancellationToken cancellationToken = default)
            => Task.FromResult(new VoiceDraftRequest { Transcript = transcript });

        public Task<ShAgentTargetValidationResult> ValidateOwnedOrAccessibleTargetAsync(Guid currentUserId, string intent, VoiceDraftPayload draft, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult(new ShAgentTargetValidationResult { IsValid = true });

        public Task<ShAgentTodoCompletionResult> SetTodosCompletionAsync(
            Guid currentUserId,
            IReadOnlyList<Guid>? todoIds,
            IReadOnlyList<string>? todoTitles,
            Guid? noteIdHint,
            bool isCompleted,
            ShAgentPageContext? pageContext,
            CancellationToken cancellationToken = default)
        {
            CompletionCalls++;
            LastTitles = todoTitles;
            return Task.FromResult(CompletionResult);
        }
    }
}
