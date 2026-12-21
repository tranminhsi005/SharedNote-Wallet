using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Infrastructure.Services;

namespace SharedNote.UnitTests.Services;

public sealed class ShLiveSessionTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("SET_VIA_USER_SECRETS_OR_ENV")]
    public void IssueTicket_WithoutRealApiKey_ReturnsFallbackRequired(string? apiKey)
    {
        var service = CreateService(apiKey);

        var result = service.IssueTicket(Guid.NewGuid(), "Kore");

        Assert.False(result.LiveAvailable);
        Assert.Equal("missing_api_key", result.FallbackReason);
        Assert.Null(result.Ticket);
    }

    [Fact]
    public void IssueTicket_And_TryConsumeTicket_IssuesSingleUseTicketAndNormalizesVoice()
    {
        var service = CreateService("fake-gemini-key");
        var userId = Guid.NewGuid();

        var issued = service.IssueTicket(userId, "kore");

        Assert.True(issued.LiveAvailable);
        Assert.False(string.IsNullOrWhiteSpace(issued.Ticket));
        Assert.Equal("Kore", issued.VoiceName);
        Assert.Equal(GeminiShLiveSessionService.DefaultLiveModel, issued.Model);
        Assert.NotNull(issued.ExpiresAt);

        var firstConsume = service.TryConsumeTicket(issued.Ticket!, out var payload);
        Assert.True(firstConsume);
        Assert.Equal(userId, payload.UserId);
        Assert.Equal("Kore", payload.VoiceName);

        // Single-use ticket must reject replay
        var secondConsume = service.TryConsumeTicket(issued.Ticket!, out _);
        Assert.False(secondConsume);
    }

    [Fact]
    public void IssueTicket_UnknownVoice_FallsBackToDefaultVoice()
    {
        var service = CreateService("fake-gemini-key");

        var issued = service.IssueTicket(Guid.NewGuid(), "NotARealVoice");

        Assert.True(issued.LiveAvailable);
        Assert.Equal(GeminiShLiveSessionService.DefaultLiveVoice, issued.VoiceName);
    }

    [Fact]
    public void BuildSetupPayload_UsesAudioOnly_OmitsLanguageCode_AndPrefixesModel()
    {
        var payload = GeminiShLiveSessionService.BuildSetupPayload(
            "gemini-2.5-flash-native-audio-preview-12-2025",
            "Aoede");

        var setup = payload["setup"]!.AsObject();
        Assert.Equal("models/gemini-2.5-flash-native-audio-preview-12-2025", setup["model"]!.GetValue<string>());

        var genConfig = setup["generationConfig"]!.AsObject();
        var modalities = genConfig["responseModalities"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        Assert.Equal(["AUDIO"], modalities);

        var speechConfig = genConfig["speechConfig"]!.AsObject();
        Assert.False(speechConfig.ContainsKey("languageCode"));
        Assert.False(speechConfig.ContainsKey("language_code"));
        Assert.Equal(
            "Aoede",
            speechConfig["voiceConfig"]!["prebuiltVoiceConfig"]!["voiceName"]!.GetValue<string>());

        Assert.NotNull(setup["inputAudioTranscription"]);
        Assert.NotNull(setup["outputAudioTranscription"]);

        var sysText = setup["systemInstruction"]!["parts"]![0]!["text"]!.GetValue<string>();
        Assert.Contains("LIVE VOICE", sysText);
    }

    [Fact]
    public void BuildLiveToolsPayload_NormalizesSchemaTypesToUppercase_AndContainsCoreTools()
    {
        var tools = GeminiShLiveSessionService.BuildLiveToolsPayload();
        var declarations = tools[0]!["functionDeclarations"]!.AsArray();
        var names = declarations.Select(d => d!["name"]!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);

        Assert.Contains("list_notes", names);
        Assert.Contains("set_todos_completion", names);
        Assert.Contains("prepare_ui_action", names);
        Assert.Contains("get_overview_report", names);

        var allowedUpperTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "OBJECT", "STRING", "INTEGER", "NUMBER", "BOOLEAN", "ARRAY"
        };

        AssertAllSchemaTypesUppercase(tools, allowedUpperTypes);
    }

    [Theory]
    [InlineData("delete_note")]
    [InlineData("delete_wallet")]
    [InlineData("revoke_share")]
    [InlineData("empty_trash")]
    public async Task ExecutePrepareUiActionToolAsync_RejectsDisallowedIntents(string intent)
    {
        var args = JsonDocument.Parse(JsonSerializer.Serialize(new { intent })).RootElement;
        var stubData = new StubShAgentDataService();

        var (action, choices, _, toolPayload) = await GeminiShAgentService.ExecutePrepareUiActionToolAsync(
            stubData,
            Guid.NewGuid(),
            args,
            new ShAgentPageContext { CurrentPath = "/notes", PageTitle = "Ghi chú" },
            "xóa ghi chú",
            alreadyCompletedTodos: false,
            CancellationToken.None);

        Assert.Null(action);
        Assert.Empty(choices);

        var json = JsonSerializer.SerializeToElement(toolPayload);
        Assert.False(json.GetProperty("ok").GetBoolean());
        Assert.Contains("không được phép", json.GetProperty("error").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CamelJsonOptions_SerializesUiActionAndDraftInCamelCase()
    {
        var payload = new
        {
            type = "ui_action",
            action = new ShAgentUiAction
            {
                Type = "draft",
                Intent = "create_note",
                NavigatePath = "/notes",
                TargetLabel = "Ghi chú mới",
                Draft = new VoiceDraftPayload
                {
                    NoteTitle = "đi hớt tóc",
                    NoteExpiresAt = "2026-12-21T14:00:00"
                }
            },
            invalidateQueries = false
        };

        var json = JsonSerializer.Serialize(payload, GeminiShLiveSessionService.CamelJsonOptions);
        using var doc = JsonDocument.Parse(json);
        var actionEl = doc.RootElement.GetProperty("action");

        Assert.True(actionEl.TryGetProperty("navigatePath", out var navEl));
        Assert.Equal("/notes", navEl.GetString());
        Assert.True(actionEl.TryGetProperty("type", out var typeEl));
        Assert.Equal("draft", typeEl.GetString());
        Assert.True(actionEl.TryGetProperty("intent", out var intentEl));
        Assert.Equal("create_note", intentEl.GetString());
        Assert.True(actionEl.TryGetProperty("targetLabel", out var labelEl));
        Assert.Equal("Ghi chú mới", labelEl.GetString());
        Assert.False(actionEl.TryGetProperty("NavigatePath", out _));
        Assert.False(actionEl.TryGetProperty("Type", out _));

        var draftEl = actionEl.GetProperty("draft");
        Assert.True(draftEl.TryGetProperty("noteTitle", out var titleEl));
        Assert.Equal("đi hớt tóc", titleEl.GetString());
        Assert.False(draftEl.TryGetProperty("NoteTitle", out _));
    }

    [Fact]
    public void BuildSetupPayload_WithInitialContextEnvelope_EmbedsContextAndOmitsLanguageCode()
    {
        var envelope = "{\"clientNowIso\":\"2026-12-21T15:00:00+07:00\",\"page\":\"/notes\"}";
        var payload = GeminiShLiveSessionService.BuildSetupPayload(
            "gemini-2.5-flash-native-audio-preview-12-2025",
            "Aoede",
            envelope);

        var setup = payload["setup"]!.AsObject();
        var sysText = setup["systemInstruction"]!["parts"]![0]!["text"]!.GetValue<string>();
        Assert.Contains("[NGỮ CẢNH HỆ THỐNG HIỆN TẠI]", sysText);
        Assert.Contains(envelope, sysText);

        var speechConfig = setup["generationConfig"]!["speechConfig"]!.AsObject();
        Assert.False(speechConfig.ContainsKey("languageCode"));
        Assert.False(speechConfig.ContainsKey("language_code"));
    }

    [Fact]
    public async Task TryResolveMissedLiveActionAsync_ResolvesNavigateAndCreateNote()
    {
        var stubData = new StubShAgentDataService();
        var userId = Guid.NewGuid();
        var ctx = new ShAgentPageContext { CurrentPath = "/dashboard", PageTitle = "Tổng quan" };

        var (navAction, navChoices, navInvalidate) = await GeminiShLiveSessionService.TryResolveMissedLiveActionAsync(
            stubData,
            userId,
            "Mở trang ví cá nhân",
            ctx,
            "2026-12-21T10:00:00+07:00",
            CancellationToken.None);

        Assert.NotNull(navAction);
        Assert.Equal("navigate", navAction!.Type);
        Assert.Equal("/wallets", navAction.NavigatePath);
        Assert.Empty(navChoices);
        Assert.False(navInvalidate);

        var (noteAction, noteChoices, noteInvalidate) = await GeminiShLiveSessionService.TryResolveMissedLiveActionAsync(
            stubData,
            userId,
            "Tạo ghi chú 2 giờ chiều đi hớt tóc hôm nay",
            ctx,
            "2026-12-21T10:00:00+07:00",
            CancellationToken.None);

        Assert.NotNull(noteAction);
        Assert.Equal("create_note", noteAction!.Intent);
        Assert.Equal("/notes", noteAction.NavigatePath);
        Assert.Equal("đi hớt tóc", noteAction.Draft?.NoteTitle);
        Assert.Empty(noteChoices);
        Assert.False(noteInvalidate);
    }

    [Theory]
    [InlineData("Số dư ví của tôi là bao nhiêu?")]
    [InlineData("Xóa ghi chú đi học")]
    public async Task TryResolveMissedLiveActionAsync_IgnoresReadQuestionsAndRefusesDeletes(string utterance)
    {
        var stubData = new StubShAgentDataService();
        var (action, choices, invalidate) = await GeminiShLiveSessionService.TryResolveMissedLiveActionAsync(
            stubData,
            Guid.NewGuid(),
            utterance,
            new ShAgentPageContext { CurrentPath = "/dashboard", PageTitle = "Tổng quan" },
            "2026-12-21T10:00:00+07:00",
            CancellationToken.None);

        Assert.Null(action);
        Assert.Empty(choices);
        Assert.False(invalidate);
    }

    private static void AssertAllSchemaTypesUppercase(JsonNode? node, HashSet<string> allowed)
    {
        if (node is JsonObject obj)
        {
            if (obj.TryGetPropertyValue("type", out var typeNode) &&
                typeNode is JsonValue val &&
                val.TryGetValue<string>(out var typeStr))
            {
                Assert.Contains(typeStr, allowed);
            }

            foreach (var kvp in obj)
            {
                AssertAllSchemaTypesUppercase(kvp.Value, allowed);
            }
        }
        else if (node is JsonArray arr)
        {
            foreach (var item in arr)
            {
                AssertAllSchemaTypesUppercase(item, allowed);
            }
        }
    }

    private static GeminiShLiveSessionService CreateService(string? apiKey)
    {
        var dict = new Dictionary<string, string?>();
        if (apiKey is not null)
        {
            dict["AI:ApiKey"] = apiKey;
        }
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
        var services = new ServiceCollection().BuildServiceProvider();
        return new GeminiShLiveSessionService(
            config,
            services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<GeminiShLiveSessionService>.Instance);
    }

    private sealed class StubShAgentDataService : IShAgentDataService
    {
        public Task<object> GetPageSnapshotAsync(Guid currentUserId, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult<object>(new { });

        public Task<object> ExecuteReadToolAsync(Guid currentUserId, string toolName, JsonElement args, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult<object>(new { });

        public Task<VoiceDraftRequest> BuildScopedVoiceDraftContextAsync(Guid currentUserId, string transcript, ShAgentPageContext? pageContext, string? clientNowIso, CancellationToken cancellationToken = default)
            => Task.FromResult(new VoiceDraftRequest { Transcript = transcript, CurrentPath = pageContext?.CurrentPath, ClientNowIso = clientNowIso });

        public Task<ShAgentTargetValidationResult> ValidateOwnedOrAccessibleTargetAsync(Guid currentUserId, string intent, VoiceDraftPayload draft, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult(new ShAgentTargetValidationResult { IsValid = true });

        public Task<ShAgentTodoCompletionResult> SetTodosCompletionAsync(Guid currentUserId, IReadOnlyList<Guid>? todoIds, IReadOnlyList<string>? todoTitles, Guid? noteIdHint, bool isCompleted, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult(new ShAgentTodoCompletionResult { IsCompleted = isCompleted });
    }
}
