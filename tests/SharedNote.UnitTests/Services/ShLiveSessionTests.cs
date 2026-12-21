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
            => Task.FromResult(new VoiceDraftRequest { Transcript = transcript });

        public Task<ShAgentTargetValidationResult> ValidateOwnedOrAccessibleTargetAsync(Guid currentUserId, string intent, VoiceDraftPayload draft, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult(new ShAgentTargetValidationResult { IsValid = true });

        public Task<ShAgentTodoCompletionResult> SetTodosCompletionAsync(Guid currentUserId, IReadOnlyList<Guid>? todoIds, IReadOnlyList<string>? todoTitles, Guid? noteIdHint, bool isCompleted, ShAgentPageContext? pageContext, CancellationToken cancellationToken = default)
            => Task.FromResult(new ShAgentTodoCompletionResult { IsCompleted = isCompleted });
    }
}
