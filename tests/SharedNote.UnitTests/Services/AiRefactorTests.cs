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
        Assert.Equal(1, handler.CallCount);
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
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GeminiServices_DefaultModelAndThinkingLevel_UseGemini35FlashMinimal()
    {
        var handler = new QueuedHttpHandler(
            JsonCandidate("{\"intent\":\"create_note\",\"summary\":\"Tạo ghi chú\",\"draft\":{\"noteTitle\":\"Test\"}}"),
            JsonCandidate("Xin chào!"));
        var voiceService = CreateVoiceDraftService(handler, apiKey: "fake-key", model: null);
        await voiceService.ParseAsync(new VoiceDraftRequest { Transcript = "tạo ghi chú Test" });

        var shService = CreateShAgentService(new StubShAgentDataService(), handler, apiKey: "fake-key", model: null);
        await shService.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "xin chào" });

        Assert.Equal(2, handler.Requests.Count);
        foreach (var req in handler.Requests)
        {
            Assert.Contains("v1beta/models/gemini-3.5-flash:generateContent", req.Uri);
            using var doc = JsonDocument.Parse(req.Body);
            var thinkingConfig = doc.RootElement.GetProperty("generationConfig").GetProperty("thinkingConfig");
            Assert.Equal("MINIMAL", thinkingConfig.GetProperty("thinkingLevel").GetString());
            Assert.False(thinkingConfig.TryGetProperty("thinkingBudget", out _));
        }
    }

    [Fact]
    public async Task GeminiServices_ThinkingConfigAdaptsForGemini25AndGemini4()
    {
        var handler = new QueuedHttpHandler(
            JsonCandidate("OK"),
            JsonCandidate("OK"));

        var g25 = CreateShAgentService(new StubShAgentDataService(), handler, apiKey: "fake-key", model: "gemini-2.5-flash", thinkingLevel: "minimal");
        await g25.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "xin chào" });

        var g4 = CreateShAgentService(new StubShAgentDataService(), handler, apiKey: "fake-key", model: "gemini-4-neon", thinkingLevel: "minimal");
        await g4.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "xin chào" });

        Assert.Equal(2, handler.Requests.Count);
        using (var doc25 = JsonDocument.Parse(handler.Requests[0].Body))
        {
            var tc25 = doc25.RootElement.GetProperty("generationConfig").GetProperty("thinkingConfig");
            Assert.Equal(0, tc25.GetProperty("thinkingBudget").GetInt32());
            Assert.False(tc25.TryGetProperty("thinkingLevel", out _));
        }
        using (var doc4 = JsonDocument.Parse(handler.Requests[1].Body))
        {
            var tc4 = doc4.RootElement.GetProperty("generationConfig").GetProperty("thinkingConfig");
            Assert.Equal("LOW", tc4.GetProperty("thinkingLevel").GetString());
            Assert.False(tc4.TryGetProperty("thinkingBudget", out _));
        }
    }

    [Fact]
    public async Task ShAgent_ShortCircuitsActionAndChoices_ButLoopsForReadTools()
    {
        // 1. prepare_ui_action success -> 1 call
        var navRound = JsonSerializer.Serialize(new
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
                                    args = new { intent = "navigate", navigatePath = "/todos", targetLabel = "Công việc" }
                                }
                            }
                        }
                    }
                }
            }
        });
        var navHandler = new QueuedHttpHandler((HttpStatusCode.OK, navRound), JsonCandidate("Unused"));
        var navService = CreateShAgentService(new StubShAgentDataService(), navHandler, apiKey: "fake-key");
        var navResp = await navService.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "mở trang công việc" });
        Assert.Equal(1, navHandler.CallCount);
        Assert.Equal("/todos", navResp.Action.NavigatePath);
        Assert.Equal("gemini", navResp.Source);

        // 2. prepare_ui_action NeedsSelection -> 1 call with choices
        var w1 = Guid.NewGuid();
        var txRound = JsonSerializer.Serialize(new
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
                                    args = new { intent = "create_transaction", draft = new { transactionType = 2, transactionAmount = 50000 } }
                                }
                            }
                        }
                    }
                }
            }
        });
        var choiceStub = new StubShAgentDataService
        {
            ValidationResult = new ShAgentTargetValidationResult
            {
                IsValid = false,
                NeedsSelection = true,
                MissingTargetKind = "wallet",
                ErrorMessage = "Bạn muốn chọn ví nào cho giao dịch này?",
                AvailableChoices = [new ShAgentChoiceOption { Id = w1.ToString(), Label = "Ví 7/12" }]
            }
        };
        var choiceHandler = new QueuedHttpHandler((HttpStatusCode.OK, txRound), JsonCandidate("Unused"));
        var choiceService = CreateShAgentService(choiceStub, choiceHandler, apiKey: "fake-key");
        var choiceResp = await choiceService.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "chi 50k" });
        Assert.Equal(1, choiceHandler.CallCount);
        Assert.Single(choiceResp.Choices);
        Assert.Equal("Bạn muốn chọn ví nào cho giao dịch này?", choiceResp.Reply);
        Assert.Empty(choiceResp.Warnings);

        // 3. read tool -> 2 calls
        var readRound1 = JsonSerializer.Serialize(new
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
                            new { functionCall = new { name = "get_wallet_statistics", args = new { } } }
                        }
                    }
                }
            }
        });
        var readHandler = new QueuedHttpHandler((HttpStatusCode.OK, readRound1), JsonCandidate("Tổng số dư là 100.000 VND."));
        var readService = CreateShAgentService(new StubShAgentDataService(), readHandler, apiKey: "fake-key");
        var readResp = await readService.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest { Message = "tổng số dư ví" });
        Assert.Equal(2, readHandler.CallCount);
        Assert.Equal("Tổng số dư là 100.000 VND.", readResp.Reply);
        Assert.Contains("get_wallet_statistics", readResp.ToolsUsed);
    }

    [Fact]
    public async Task VoiceDraft_SkipsLeadingThoughtPart()
    {
        var walletId = Guid.NewGuid();
        var body = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        role = "model",
                        parts = new object[]
                        {
                            new { thought = true, text = "thinking about which wallet matches..." },
                            new { text = "{\"intent\":\"open_wallet\",\"summary\":\"Mở ví\",\"draft\":{\"targetName\":\"7/12\"}}" }
                        }
                    }
                }
            }
        });
        var handler = new QueuedHttpHandler((HttpStatusCode.OK, body));
        var service = CreateVoiceDraftService(handler, apiKey: "fake-key");

        var result = await service.ParseAsync(new VoiceDraftRequest
        {
            Transcript = "mở ví 7/12",
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví 7/12", CanManage = true }]
        });

        Assert.Equal("open_wallet", result.Intent);
        Assert.Equal("gemini", result.Source);
        Assert.Equal(walletId, result.Draft.TargetId);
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

    private static GeminiVoiceDraftService CreateVoiceDraftService(
        HttpMessageHandler handler,
        string apiKey,
        string? model = "gemini-3.5-flash",
        string? thinkingLevel = null)
    {
        var values = new Dictionary<string, string?> { ["AI:ApiKey"] = apiKey };
        if (model is not null) values["AI:Model"] = model;
        if (thinkingLevel is not null) values["AI:ThinkingLevel"] = thinkingLevel;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://generativelanguage.googleapis.com/") };
        return new GeminiVoiceDraftService(http, config, NullLogger<GeminiVoiceDraftService>.Instance);
    }

    private static GeminiShAgentService CreateShAgentService(
        IShAgentDataService dataService,
        HttpMessageHandler handler,
        string apiKey,
        string? model = "gemini-3.5-flash",
        string? thinkingLevel = null)
    {
        var values = new Dictionary<string, string?> { ["AI:ApiKey"] = apiKey };
        if (model is not null) values["AI:Model"] = model;
        if (thinkingLevel is not null) values["AI:ThinkingLevel"] = thinkingLevel;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://generativelanguage.googleapis.com/") };
        return new GeminiShAgentService(http, config, dataService, NullLogger<GeminiShAgentService>.Instance);
    }

    private sealed class QueuedHttpHandler(params (HttpStatusCode Status, string Body)[] responses) : HttpMessageHandler
    {
        private readonly Queue<(HttpStatusCode Status, string Body)> _queue = new(responses);
        public int CallCount { get; private set; }
        public List<(string Uri, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            var reqBody = request.Content is not null
                ? await request.Content.ReadAsStringAsync(cancellationToken)
                : string.Empty;
            Requests.Add((request.RequestUri?.ToString() ?? string.Empty, reqBody));

            var (status, body) = _queue.Count > 0
                ? _queue.Dequeue()
                : (HttpStatusCode.ServiceUnavailable, "{}");

            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class StubShAgentDataService : IShAgentDataService
    {
        public int CompletionCalls { get; private set; }
        public IReadOnlyList<string>? LastTitles { get; private set; }
        public string? LastToolName { get; private set; }
        public ShAgentTodoCompletionResult CompletionResult { get; init; } = new();
        public ShAgentTargetValidationResult ValidationResult { get; init; } = new() { IsValid = true };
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
            => Task.FromResult(ValidationResult);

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
