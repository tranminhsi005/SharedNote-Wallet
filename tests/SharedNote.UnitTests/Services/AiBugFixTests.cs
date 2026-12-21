using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Application.Services.Ai;
using SharedNote.Infrastructure.Services;

namespace SharedNote.UnitTests.Services;

public sealed class AiBugFixTests
{
    private const string NowVn = "2026-12-21T13:59:00+07:00";

    [Theory]
    [InlineData("Tôi muốn tạo ghi chú 2 giờ đi hớt tóc hôm nay")]
    [InlineData("Tôi muốn tạo ghi chú mới là 2:00 chiều đi hớt tóc trong ngày hôm nay")]
    public void CreateNote_ExtractsCleanTitleAndToday14hLocal(string transcript)
    {
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = transcript,
            ClientNowIso = NowVn
        });

        Assert.Equal("create_note", res.Intent);
        Assert.Equal("đi hớt tóc", res.Draft.NoteTitle);
        Assert.Equal("2026-12-21T14:00:00+07:00", res.Draft.NoteExpiresAt);
    }

    [Fact]
    public void UpdateComment_MatchesExistingCommentAndExtractsNewContent()
    {
        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();
        var otherCommentId = Guid.NewGuid();

        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = "sửa bình luận đem kem chống nắng Thành A B C",
            CurrentPath = $"/notes/{noteId}",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "chụp hình Tết", CanManage = true }],
            Comments =
            [
                new VoiceDraftCommentItem { Id = otherCommentId, NoteId = noteId, Content = "mua áo dài" },
                new VoiceDraftCommentItem { Id = commentId, NoteId = noteId, Content = "đem kem chống nắng" }
            ]
        });

        Assert.Equal("update_comment", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal(commentId, res.Draft.CommentId);
        Assert.Equal("A B C", res.Draft.CommentContent);
    }

    [Fact]
    public void CreateTodo_SplitsRepeatedMangPrefixItemsIntoFiveSeparateTodos()
    {
        var noteId = Guid.NewGuid();
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = "thêm các công việc sau cho Ghi chú đi học là mang tập mang sách mang Gươm mang viết mang máy tính",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "đi học", CanManage = true }]
        });

        Assert.Equal("create_todo", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.NotNull(res.Draft.TodoItems);
        Assert.Equal(
            ["mang tập", "mang sách", "mang Gươm", "mang viết", "mang máy tính"],
            res.Draft.TodoItems!.Select(x => x.Title).ToArray());
    }

    [Fact]
    public void CreateTodo_SplitsMixedListWithDefaultAndPerItemPriorityOverride()
    {
        var noteId = Guid.NewGuid();
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = "thêm các công việc test một test hai test ba và Final test với mức độ là trung bình riêng Final test mức độ là cao",
            CurrentPath = $"/notes/{noteId}",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "đi học", CanManage = true }]
        });

        Assert.Equal("create_todo", res.Intent);
        Assert.NotNull(res.Draft.TodoItems);
        Assert.Equal(4, res.Draft.TodoItems!.Count);
        Assert.Equal("test một", res.Draft.TodoItems[0].Title);
        Assert.Equal(2, res.Draft.TodoItems[0].Priority);
        Assert.Equal("test hai", res.Draft.TodoItems[1].Title);
        Assert.Equal(2, res.Draft.TodoItems[1].Priority);
        Assert.Equal("test ba", res.Draft.TodoItems[2].Title);
        Assert.Equal(2, res.Draft.TodoItems[2].Priority);
        Assert.Equal("Final test", res.Draft.TodoItems[3].Title);
        Assert.Equal(3, res.Draft.TodoItems[3].Priority);
    }

    [Theory]
    [InlineData("cập nhật mức độ công việc mướn đồ ở Yến Hồng thành cao", "mướn đồ ở Yến Hồng", 3)]
    [InlineData("đổi mức độ ưu tiên công việc làm slide thành khẩn cấp", "làm slide", 4)]
    public void UpdateTodoPriority_SetsPriorityWithoutOverwritingTitle(string transcript, string existingTitle, int expectedPriority)
    {
        var noteId = Guid.NewGuid();
        var todoId = Guid.NewGuid();

        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = transcript,
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Công việc", CanManage = true }],
            Todos = [new VoiceDraftTodoItem { Id = todoId, NoteId = noteId, Title = existingTitle }]
        });

        Assert.Equal("update_todo", res.Intent);
        Assert.Equal(todoId, res.Draft.TodoId);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal(expectedPriority, res.Draft.TodoPriority);
        Assert.Null(res.Draft.TodoTitle);
    }

    [Theory]
    [InlineData("Tôi muốn Lọc trạng thái của lịch công việc là đã hoàn thành", "done", null, null, null)]
    [InlineData("lọc công việc quá hạn ưu tiên cao sắp xếp ngày tạo giảm dần", "overdue", 3, "createdAt", "desc")]
    [InlineData("xóa bộ lọc công việc", "all", 0, null, null)]
    public void FilterTodos_ParsesStatusPriorityAndSort(
        string transcript,
        string expectedStatus,
        int? expectedPriority,
        string? expectedSortBy,
        string? expectedSortDir)
    {
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = transcript,
            CurrentPath = "/todos"
        });

        Assert.Equal("filter_todos", res.Intent);
        Assert.Equal("/todos", res.Draft.NavigatePath);
        Assert.Equal(expectedStatus, res.Draft.TodoFilterStatus);
        Assert.Equal(expectedPriority, res.Draft.TodoFilterPriority);
        Assert.Equal(expectedSortBy, res.Draft.TodoSortBy);
        Assert.Equal(expectedSortDir, res.Draft.TodoSortDirection);
    }

    [Theory]
    [InlineData("Tôi muốn xem ví của tôi", "/wallets")]
    [InlineData("Tôi muốn xem các ví của tôi", "/wallets")]
    [InlineData("Tôi muốn di chuyển đến trang trí", "/wallets")]
    [InlineData("Tôi muốn di chuyển đến trang ví", "/wallets")]
    [InlineData("Tôi muốn quay về trang tổng quan", "/dashboard")]
    public void Navigate_HandlesPossessiveWalletsSttTypoAndReturnDashboard(string transcript, string expectedPath)
    {
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest { Transcript = transcript });

        Assert.Equal("navigate", res.Intent);
        Assert.Equal(expectedPath, res.Draft.NavigatePath);
    }

    [Theory]
    [InlineData("Tôi muốn xem phí học bổng")]
    [InlineData("Mở phí học bổng")]
    [InlineData("Xem chi tiết phí học bổng")]
    [InlineData("Tôi muốn xem ví học bổng")]
    public void OpenWallet_HandlesPhiSttHomophoneAndResolvesHocBong(string transcript)
    {
        var walletId = Guid.NewGuid();
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = transcript,
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Học bổng", CanManage = true }]
        });

        Assert.Equal("open_wallet", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal($"/wallets/{walletId}", res.Draft.NavigatePath);
    }

    [Fact]
    public async Task ChatAsync_OfflineFallback_HandlesAllReportedCommandsEndToEnd()
    {
        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();
        var walletId = Guid.NewGuid();

        var stubData = new StubDataService
        {
            Context = new VoiceDraftRequest
            {
                Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "chụp hình Tết", CanManage = true }],
                Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Học bổng", CanManage = true }],
                Comments = [new VoiceDraftCommentItem { Id = commentId, NoteId = noteId, Content = "đem kem chống nắng" }]
            }
        };

        var service = CreateShAgent(stubData);

        var noteRes = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "Tôi muốn tạo ghi chú 2 giờ đi hớt tóc hôm nay",
            ClientNowIso = NowVn
        });
        Assert.Equal("create_note", noteRes.Action.Intent);
        Assert.Equal("đi hớt tóc", noteRes.Action.Draft?.NoteTitle);
        Assert.Equal("2026-12-21T14:00:00+07:00", noteRes.Action.Draft?.NoteExpiresAt);

        var commentRes = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "sửa bình luận đem kem chống nắng Thành A B C",
            PageContext = new ShAgentPageContext { CurrentPath = $"/notes/{noteId}", ActiveEntityType = "note", ActiveEntityId = noteId }
        });
        Assert.Equal("update_comment", commentRes.Action.Intent);
        Assert.Equal(commentId, commentRes.Action.Draft?.CommentId);
        Assert.Equal("A B C", commentRes.Action.Draft?.CommentContent);

        var filterRes = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "Tôi muốn Lọc trạng thái của lịch công việc là đã hoàn thành",
            PageContext = new ShAgentPageContext { CurrentPath = "/todos" }
        });
        Assert.Equal("filter_todos", filterRes.Action.Intent);
        Assert.Equal("/todos", filterRes.Action.NavigatePath);
        Assert.Equal("done", filterRes.Action.Draft?.TodoFilterStatus);

        var walletsNav = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "Tôi muốn xem ví của tôi"
        });
        Assert.Equal("navigate", walletsNav.Action.Intent);
        Assert.Equal("/wallets", walletsNav.Action.NavigatePath);

        var typoNav = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "Tôi muốn di chuyển đến trang trí"
        });
        Assert.Equal("navigate", typoNav.Action.Intent);
        Assert.Equal("/wallets", typoNav.Action.NavigatePath);

        var dashNav = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "Tôi muốn quay về trang tổng quan"
        });
        Assert.Equal("navigate", dashNav.Action.Intent);
        Assert.Equal("/dashboard", dashNav.Action.NavigatePath);

        var walletOpen = await service.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "Tôi muốn xem phí học bổng"
        });
        Assert.Equal("open_wallet", walletOpen.Action.Intent);
        Assert.Equal($"/wallets/{walletId}", walletOpen.Action.NavigatePath);
    }

    [Fact]
    public void PinNote_RecognizesGameSttHomophone()
    {
        var noteId = Guid.NewGuid();
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = "Tôi muốn game ghi chú chụp hình Tết",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "chụp hình Tết", CanManage = true }]
        });

        Assert.Equal("pin_note", res.Intent);
        Assert.True(res.Draft.NotePinAction);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal("/notes", res.Draft.NavigatePath);
    }

    [Theory]
    [InlineData("Tôi muốn lọc ưu tiên của lịch công việc là cao", null, 3, null)]
    [InlineData("lọc công việc khẩn cấp", null, 4, null)]
    [InlineData("xem công việc đã hoàn thành", "done", null, null)]
    [InlineData("tìm công việc chưa hoàn thành", "open", null, null)]
    [InlineData("lọc công việc có tên mua sữa", null, null, "mua sữa")]
    public void FilterTodos_HandlesPriorityStandaloneViewVerbsAndKeyword(
        string transcript,
        string? expectedStatus,
        int? expectedPriority,
        string? expectedSearch)
    {
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = transcript,
            CurrentPath = "/todos"
        });

        Assert.Equal("filter_todos", res.Intent);
        Assert.Equal("/todos", res.Draft.NavigatePath);
        Assert.Equal(expectedStatus, res.Draft.TodoFilterStatus);
        Assert.Equal(expectedPriority, res.Draft.TodoFilterPriority);
        Assert.Equal(expectedSearch, res.Draft.SearchQuery);
    }

    [Fact]
    public void FilterTodos_WithNotePrepositionO_ExtractsNoteAndStatus()
    {
        var diHocId = Guid.NewGuid();
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = "lọc công việc ở ghi chú đi học đã hoàn thành",
            Notes = [new VoiceDraftTargetItem { Id = diHocId, Name = "đi học", CanManage = true }]
        });

        Assert.Equal("filter_todos", res.Intent);
        Assert.Equal("done", res.Draft.TodoFilterStatus);
        Assert.Equal(diHocId, res.Draft.TargetId);
    }

    [Fact]
    public async Task ChatAsync_OfflineAndOnlineFilterTodos_RoutesAndUpgradesCorrectly()
    {
        var stubData = new StubDataService();
        var offlineService = CreateShAgent(stubData);

        var overdueRes = await offlineService.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "ở lịch công việc lọc trạng thái quá hạn"
        });
        Assert.Equal("filter_todos", overdueRes.Action.Intent);
        Assert.Equal("/todos", overdueRes.Action.NavigatePath);
        Assert.Equal("overdue", overdueRes.Action.Draft?.TodoFilterStatus);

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
                                        intent = "open_todo",
                                        draft = new { searchQuery = "đã hoàn thành" }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        });
        var round2 = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new { content = new { role = "model", parts = new[] { new { text = "Đã lọc công việc đã hoàn thành." } } } }
            }
        });
        var onlineService = CreateShAgent(stubData, apiKey: "fake-key", handler: new QueuedHandler(round1, round2));
        var upgraded = await onlineService.ChatAsync(Guid.NewGuid(), new ShAgentChatRequest
        {
            Message = "lọc công việc đã hoàn thành",
            PageContext = new ShAgentPageContext { CurrentPath = "/todos" }
        });

        Assert.Equal("filter_todos", upgraded.Action.Intent);
        Assert.Equal("/todos", upgraded.Action.NavigatePath);
        Assert.Equal("done", upgraded.Action.Draft?.TodoFilterStatus);
        Assert.Null(upgraded.Action.Draft?.SearchQuery);
    }

    private static GeminiShAgentService CreateShAgent(
        IShAgentDataService dataService,
        string apiKey = "SET_VIA_ENV",
        HttpMessageHandler? handler = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AI:ApiKey"] = apiKey,
                ["AI:Model"] = "gemini-2.5-flash"
            })
            .Build();
        var http = new HttpClient(handler ?? new NoOpHandler()) { BaseAddress = new Uri("https://generativelanguage.googleapis.com/") };
        return new GeminiShAgentService(http, config, dataService, NullLogger<GeminiShAgentService>.Instance);
    }

    private sealed class QueuedHandler(params string[] jsonResponses) : HttpMessageHandler
    {
        private readonly Queue<string> _queue = new(jsonResponses);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = _queue.Count > 0 ? _queue.Dequeue() : "{}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class NoOpHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    }

    private sealed class StubDataService : IShAgentDataService
    {
        public VoiceDraftRequest Context { get; init; } = new();

        public Task<object> GetPageSnapshotAsync(Guid currentUserId, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult<object>(new { });

        public Task<object> ExecuteReadToolAsync(Guid currentUserId, string toolName, JsonElement args, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult<object>(new { });

        public Task<VoiceDraftRequest> BuildScopedVoiceDraftContextAsync(Guid currentUserId, string transcript, ShAgentPageContext? pageContext, string? clientNowIso, CancellationToken cancellationToken = default)
            => Task.FromResult(new VoiceDraftRequest
            {
                Transcript = transcript,
                CurrentPath = pageContext?.CurrentPath,
                ClientNowIso = clientNowIso,
                Notes = Context.Notes,
                TrashNotes = Context.TrashNotes,
                Wallets = Context.Wallets,
                Todos = Context.Todos,
                Transactions = Context.Transactions,
                Comments = Context.Comments
            });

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
            => Task.FromResult(new ShAgentTodoCompletionResult());
    }
}
