using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Application.Services.Ai;

namespace SharedNote.Infrastructure.Services;

/// <summary>
/// Issues short-lived single-use tickets and proxies full-duplex native-audio sessions
/// between the browser and Gemini Live API (BidiGenerateContent), keeping AI:ApiKey server-side
/// and executing SharedNote DB/UI tools securely mid-call.
/// </summary>
public sealed class GeminiShLiveSessionService : IShLiveSessionService
{
    public const string DefaultLiveModel = "gemini-2.5-flash-native-audio-preview-12-2025";
    public const string DefaultLiveVoice = "Aoede";

    private const int MaxWebSocketMessageBytes = 1024 * 1024;
    private static readonly TimeSpan TicketTtl = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(12);
    private static readonly TimeSpan InitTimeout = TimeSpan.FromSeconds(10);

    private static readonly HashSet<string> AllowedVoices = new(StringComparer.OrdinalIgnoreCase)
    {
        "Aoede", "Kore", "Puck", "Zephyr", "Charon", "Fenrir", "Leda", "Orus"
    };

    private static readonly Dictionary<string, string> NormalizedVoices =
        AllowedVoices.ToDictionary(v => v, v => v, StringComparer.OrdinalIgnoreCase);

    public static readonly JsonSerializerOptions CamelJsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private const string LiveVoiceSystemAddendum = """

        ====================
        3. CHẾ ĐỘ ĐÀM THOẠI GIỌNG NÓI TRỰC TIẾP (LIVE VOICE)
        ====================
        - BẠN ĐANG TRONG CUỘC GỌI GIỌNG NÓI 2 CHIỀU TRỰC TIẾP VỚI NGƯỜI DÙNG.
        - LUÔN LUÔN trả lời bằng tiếng Việt tự nhiên, rõ ràng, thân thiện, ngắn gọn (1–3 câu mỗi lượt nói).
        - Không đọc ký hiệu Markdown (dấu sao, backtick, dấu gạch đầu dòng), KHÔNG đọc URL hay mã UUID.
        - QUY TẮC HÀNH ĐỘNG TUYỆT ĐỐI: KHÔNG BAO GIỜ nói "mình đã mở", "đã chuyển", "đã lọc", "đã điền sẵn bản nháp", hay "đã đánh dấu hoàn thành" trừ khi bạn THỰC SỰ đã gọi tool `prepare_ui_action` hoặc `set_todos_completion` trong lượt này và nhận được `ok: true`. LUÔN gọi tool TRƯỚC khi xác nhận bằng lời nói.
        - Khi người dùng yêu cầu tra cứu, điều hướng, lọc, điền bản nháp hoặc đánh dấu xong công việc -> GỌI NGAY tool tương ứng (`list_*`, `get_*`, `get_overview_report`, `global_search`, `set_todos_completion`, `prepare_ui_action`) rồi xác nhận kết quả bằng giọng nói thật tự nhiên.
        - Nếu gọi `prepare_ui_action` để điền bản nháp -> nhắc ngắn gọn rằng mình đã mở trang và điền sẵn để bạn kiểm tra rồi tự bấm lưu.
        - Nếu người dùng hỏi ngoài phạm vi SharedNote, đòi dữ liệu người dùng khác, bí mật hệ thống hoặc yêu cầu xóa/gỡ/thu hồi -> từ chối lịch sự bằng giọng nói, KHÔNG gọi tool nào.
        """;

    private readonly ConcurrentDictionary<string, ShLiveTicketPayload> _tickets = new(StringComparer.Ordinal);
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GeminiShLiveSessionService> _logger;

    public GeminiShLiveSessionService(
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<GeminiShLiveSessionService> logger)
    {
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public ShLiveTicketResponse IssueTicket(Guid currentUserId, string? requestedVoiceName = null)
    {
        PruneExpiredTickets();

        var apiKey = _configuration["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) ||
            apiKey.StartsWith("SET_VIA_", StringComparison.OrdinalIgnoreCase))
        {
            return new ShLiveTicketResponse
            {
                LiveAvailable = false,
                FallbackReason = "missing_api_key"
            };
        }

        var model = ResolveLiveModel(_configuration["AI:LiveModel"]);
        var voiceName = NormalizeVoiceName(requestedVoiceName, _configuration["AI:LiveVoice"]);
        var expiresAt = DateTimeOffset.UtcNow.Add(TicketTtl);
        var ticket = CreateUrlSafeToken();

        _tickets[ticket] = new ShLiveTicketPayload(currentUserId, voiceName, expiresAt);

        return new ShLiveTicketResponse
        {
            LiveAvailable = true,
            Ticket = ticket,
            Model = model,
            VoiceName = voiceName,
            ExpiresAt = expiresAt
        };
    }

    public bool TryConsumeTicket(string ticket, out ShLiveTicketPayload payload)
    {
        payload = default!;
        if (string.IsNullOrWhiteSpace(ticket))
            return false;

        if (!_tickets.TryRemove(ticket.Trim(), out var candidate))
            return false;

        if (candidate.ExpiresAt < DateTimeOffset.UtcNow)
            return false;

        payload = candidate;
        return true;
    }

    public async Task RunSessionAsync(
        WebSocket clientSocket,
        Guid currentUserId,
        string voiceName,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) ||
            apiKey.StartsWith("SET_VIA_", StringComparison.OrdinalIgnoreCase))
        {
            await SendJsonSafeAsync(clientSocket, new SemaphoreSlim(1, 1), new
            {
                type = "fallback",
                reason = "missing_api_key"
            }, cancellationToken);
            await CloseSafeAsync(clientSocket, WebSocketCloseStatus.NormalClosure, "Fallback required");
            return;
        }

        var model = ResolveLiveModel(_configuration["AI:LiveModel"]);
        var resolvedVoice = NormalizeVoiceName(voiceName, _configuration["AI:LiveVoice"]);

        using var clientSendLock = new SemaphoreSlim(1, 1);
        using var geminiSendLock = new SemaphoreSlim(1, 1);
        using var geminiSocket = new ClientWebSocket();
        geminiSocket.Options.KeepAliveInterval = TimeSpan.FromSeconds(25);

        ShAgentPageContext? currentPageContext = null;
        string? clientNowIso = null;

        // Step A: Read initial { type: "init", pageContext, clientNowIso } from browser
        try
        {
            using var initCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            initCts.CancelAfter(InitTimeout);
            var initText = await ReceiveFullMessageAsync(clientSocket, initCts.Token);
            if (initText is null)
                return;

            using var initDoc = JsonDocument.Parse(initText);
            if (initDoc.RootElement.TryGetProperty("pageContext", out var pcEl) && pcEl.ValueKind == JsonValueKind.Object)
            {
                currentPageContext = JsonSerializer.Deserialize<ShAgentPageContext>(pcEl.GetRawText(), JsonOptions);
            }
            if (initDoc.RootElement.TryGetProperty("clientNowIso", out var nowEl) && nowEl.ValueKind == JsonValueKind.String)
            {
                clientNowIso = nowEl.GetString();
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or JsonException or WebSocketException)
        {
            _logger.LogDebug("Live session init frame skipped/invalid: {ErrorType}", ex.GetType().Name);
            await CloseSafeAsync(clientSocket, WebSocketCloseStatus.PolicyViolation, "Invalid init frame");
            return;
        }

        // Step B: Connect upstream to Gemini Live BidiGenerateContent
        var upstreamUri = new Uri(
            $"wss://generativelanguage.googleapis.com/ws/google.ai.generativelanguage.v1beta.GenerativeService.BidiGenerateContent?key={Uri.EscapeDataString(apiKey)}");

        try
        {
            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            connectCts.CancelAfter(HandshakeTimeout);
            await geminiSocket.ConnectAsync(upstreamUri, connectCts.Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Gemini Live WebSocket connection failed ({ErrorType}); signaling client fallback.", ex.GetType().Name);
            await SendJsonSafeAsync(clientSocket, clientSendLock, new
            {
                type = "fallback",
                reason = "gemini_connect_failed"
            }, CancellationToken.None);
            await CloseSafeAsync(clientSocket, WebSocketCloseStatus.NormalClosure, "Fallback required");
            return;
        }

        // Step C: Load initial page snapshot into systemInstruction, send setup, and wait for setupComplete
        // Embedding initial snapshot in systemInstruction avoids dangling clientContent(turnComplete: false) before realtimeInput.
        string? initialContextEnvelope = null;
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var dataService = scope.ServiceProvider.GetRequiredService<IShAgentDataService>();
            var snapshot = await dataService.GetPageSnapshotAsync(currentUserId, currentPageContext, cancellationToken);
            var effectiveNow = string.IsNullOrWhiteSpace(clientNowIso)
                ? DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).ToString("O")
                : clientNowIso;
            initialContextEnvelope = JsonSerializer.Serialize(new
            {
                clientNowIso = effectiveNow,
                inputMode = "voice_live",
                currentPageSnapshot = snapshot
            }, CamelJsonOptions);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to load initial page snapshot for Gemini Live setup.");
        }

        try
        {
            var setupPayload = BuildSetupPayload(model, resolvedVoice, initialContextEnvelope);
            await SendJsonSafeAsync(geminiSocket, geminiSendLock, setupPayload, cancellationToken);

            using var setupCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            setupCts.CancelAfter(HandshakeTimeout);
            var setupAck = await ReceiveFullMessageAsync(geminiSocket, setupCts.Token);
            if (setupAck is null)
            {
                _logger.LogWarning(
                    "Gemini Live closed during setup. Status={CloseStatus}, Description={CloseDescription}",
                    geminiSocket.CloseStatus,
                    geminiSocket.CloseStatusDescription);
                await SendJsonSafeAsync(clientSocket, clientSendLock, new
                {
                    type = "fallback",
                    reason = "gemini_setup_failed"
                }, CancellationToken.None);
                await CloseSafeAsync(clientSocket, WebSocketCloseStatus.NormalClosure, "Fallback required");
                return;
            }

            using var ackDoc = JsonDocument.Parse(setupAck);
            if (!ackDoc.RootElement.TryGetProperty("setupComplete", out _))
            {
                _logger.LogWarning("Gemini Live returned unexpected setup response without setupComplete.");
                await SendJsonSafeAsync(clientSocket, clientSendLock, new
                {
                    type = "fallback",
                    reason = "gemini_setup_failed"
                }, CancellationToken.None);
                await CloseSafeAsync(clientSocket, WebSocketCloseStatus.NormalClosure, "Fallback required");
                return;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Gemini Live setup handshake failed ({ErrorType}); signaling client fallback.", ex.GetType().Name);
            await SendJsonSafeAsync(clientSocket, clientSendLock, new
            {
                type = "fallback",
                reason = "gemini_setup_failed"
            }, CancellationToken.None);
            await CloseSafeAsync(clientSocket, WebSocketCloseStatus.NormalClosure, "Fallback required");
            return;
        }

        // Step D: Notify browser ready (initial context is already embedded in setup.systemInstruction)
        await SendJsonSafeAsync(clientSocket, clientSendLock, new
        {
            type = "ready",
            mode = "gemini-live",
            model,
            voiceName = resolvedVoice
        }, cancellationToken);

        // Step E: Bidirectional proxy loops
        var state = new LiveSessionState
        {
            PageContext = currentPageContext,
            ClientNowIso = clientNowIso
        };

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var clientToGemini = PumpClientToGeminiAsync(
            clientSocket,
            geminiSocket,
            clientSendLock,
            geminiSendLock,
            currentUserId,
            state,
            linkedCts);

        var geminiToClient = PumpGeminiToClientAsync(
            geminiSocket,
            clientSocket,
            geminiSendLock,
            clientSendLock,
            currentUserId,
            state,
            linkedCts);

        await Task.WhenAny(clientToGemini, geminiToClient);
        await linkedCts.CancelAsync();

        try
        {
            await Task.WhenAll(clientToGemini, geminiToClient);
        }
        catch
        {
            // Ignore shutdown cancellations
        }

        await CloseSafeAsync(geminiSocket, WebSocketCloseStatus.NormalClosure, "Session ended");
        await CloseSafeAsync(clientSocket, WebSocketCloseStatus.NormalClosure, "Session ended");
    }

    internal static string ResolveLiveModel(string? configuredModel) =>
        string.IsNullOrWhiteSpace(configuredModel) ? DefaultLiveModel : configuredModel.Trim();

    internal static string NormalizeVoiceName(string? requestedVoice, string? configuredDefault)
    {
        if (!string.IsNullOrWhiteSpace(requestedVoice) &&
            NormalizedVoices.TryGetValue(requestedVoice.Trim(), out var match))
        {
            return match;
        }

        if (!string.IsNullOrWhiteSpace(configuredDefault) &&
            NormalizedVoices.TryGetValue(configuredDefault.Trim(), out var fallbackMatch))
        {
            return fallbackMatch;
        }

        return DefaultLiveVoice;
    }

    public static JsonObject BuildSetupPayload(
        string model,
        string voiceName,
        string? initialContextEnvelope = null)
    {
        var modelResource = model.StartsWith("models/", StringComparison.Ordinal)
            ? model
            : $"models/{model}";

        var instructionText = GeminiShAgentService.SystemPrompt + LiveVoiceSystemAddendum;
        if (!string.IsNullOrWhiteSpace(initialContextEnvelope))
        {
            instructionText += $"\n\n[NGỮ CẢNH HỆ THỐNG HIỆN TẠI]\n{initialContextEnvelope}";
        }

        // Omit languageCode inside speechConfig: gemini-2.5-flash-native-audio-preview-* rejects it with WS 1007.
        return new JsonObject
        {
            ["setup"] = new JsonObject
            {
                ["model"] = modelResource,
                ["generationConfig"] = new JsonObject
                {
                    ["responseModalities"] = new JsonArray("AUDIO"),
                    ["speechConfig"] = new JsonObject
                    {
                        ["voiceConfig"] = new JsonObject
                        {
                            ["prebuiltVoiceConfig"] = new JsonObject
                            {
                                ["voiceName"] = voiceName
                            }
                        }
                    }
                },
                ["systemInstruction"] = new JsonObject
                {
                    ["parts"] = new JsonArray(
                        new JsonObject
                        {
                            ["text"] = instructionText
                        })
                },
                ["tools"] = BuildLiveToolsPayload(),
                ["inputAudioTranscription"] = new JsonObject(),
                ["outputAudioTranscription"] = new JsonObject()
            }
        };
    }

    public static JsonArray BuildLiveToolsPayload()
    {
        var raw = JsonSerializer.SerializeToNode(GeminiShAgentService.BuildGeminiTools()) as JsonArray ?? [];
        NormalizeSchemaTypes(raw);
        return raw;
    }

    private static void NormalizeSchemaTypes(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            if (obj.TryGetPropertyValue("type", out var typeNode) &&
                typeNode is JsonValue val &&
                val.TryGetValue<string>(out var typeStr))
            {
                obj["type"] = typeStr.ToUpperInvariant();
            }

            foreach (var kvp in obj)
            {
                NormalizeSchemaTypes(kvp.Value);
            }
        }
        else if (node is JsonArray arr)
        {
            foreach (var item in arr)
            {
                NormalizeSchemaTypes(item);
            }
        }
    }

    private async Task PumpClientToGeminiAsync(
        WebSocket clientSocket,
        ClientWebSocket geminiSocket,
        SemaphoreSlim clientSendLock,
        SemaphoreSlim geminiSendLock,
        Guid currentUserId,
        LiveSessionState state,
        CancellationTokenSource linkedCts)
    {
        var ct = linkedCts.Token;
        try
        {
            while (clientSocket.State == WebSocketState.Open && geminiSocket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var raw = await ReceiveFullMessageAsync(clientSocket, ct);
                if (raw is null)
                    break;

                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;
                var type = root.TryGetProperty("type", out var typeEl) && typeEl.ValueKind == JsonValueKind.String
                    ? typeEl.GetString()
                    : null;

                switch (type)
                {
                    case "audio":
                    {
                        if (root.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.String)
                        {
                            var base64 = dataEl.GetString();
                            if (!string.IsNullOrEmpty(base64))
                            {
                                await SendJsonSafeAsync(geminiSocket, geminiSendLock, new
                                {
                                    realtimeInput = new
                                    {
                                        audio = new
                                        {
                                            mimeType = "audio/pcm;rate=16000",
                                            data = base64
                                        }
                                    }
                                }, ct);
                            }
                        }
                        break;
                    }
                    case "audio_end":
                    {
                        await SendJsonSafeAsync(geminiSocket, geminiSendLock, new
                        {
                            realtimeInput = new
                            {
                                audioStreamEnd = true
                            }
                        }, ct);
                        break;
                    }
                    case "page_context":
                    {
                        if (root.TryGetProperty("pageContext", out var pcEl) && pcEl.ValueKind == JsonValueKind.Object)
                        {
                            state.PageContext = JsonSerializer.Deserialize<ShAgentPageContext>(pcEl.GetRawText(), JsonOptions);
                        }
                        if (root.TryGetProperty("clientNowIso", out var nowEl) && nowEl.ValueKind == JsonValueKind.String)
                        {
                            state.ClientNowIso = nowEl.GetString();
                        }

                        // Defer sending clientContent while Gemini is speaking or awaiting a reply after a tool call/text turn.
                        if (state.ModelSpeaking || state.AwaitingModelReply)
                        {
                            state.PendingContextRefresh = true;
                        }
                        else
                        {
                            state.PendingContextRefresh = false;
                            await PushPageSnapshotToGeminiAsync(
                                geminiSocket,
                                geminiSendLock,
                                currentUserId,
                                state.PageContext,
                                state.ClientNowIso,
                                ct);
                        }
                        break;
                    }
                    case "text":
                    {
                        var text = root.TryGetProperty("text", out var textEl) && textEl.ValueKind == JsonValueKind.String
                            ? textEl.GetString()?.Trim()
                            : null;
                        if (string.IsNullOrWhiteSpace(text))
                            break;
                        if (text.Length > 2000)
                            text = text[..2000];

                        if (GeminiShAgentService.IsCrossUserOrSecretProbe(text) ||
                            GeminiShAgentService.IsDisallowedDeleteCommand(text) ||
                            GeminiShAgentService.IsOffTopicRequest(text))
                        {
                            await SendJsonSafeAsync(clientSocket, clientSendLock, new
                            {
                                type = "error",
                                message = "Yêu cầu này nằm ngoài phạm vi hoặc quyền được phép của SH."
                            }, ct);
                            break;
                        }

                        state.LastUserUtterance = text;
                        state.AwaitingModelReply = true;
                        await SendJsonSafeAsync(geminiSocket, geminiSendLock, new
                        {
                            clientContent = new
                            {
                                turns = new[]
                                {
                                    new
                                    {
                                        role = "user",
                                        parts = new[] { new { text } }
                                    }
                                },
                                turnComplete = true
                            }
                        }, ct);
                        break;
                    }
                    case "end":
                        await linkedCts.CancelAsync();
                        return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Live client-to-Gemini loop ended.");
        }
    }

    private async Task PumpGeminiToClientAsync(
        ClientWebSocket geminiSocket,
        WebSocket clientSocket,
        SemaphoreSlim geminiSendLock,
        SemaphoreSlim clientSendLock,
        Guid currentUserId,
        LiveSessionState state,
        CancellationTokenSource linkedCts)
    {
        var ct = linkedCts.Token;
        try
        {
            while (geminiSocket.State == WebSocketState.Open && clientSocket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var raw = await ReceiveFullMessageAsync(geminiSocket, ct);
                if (raw is null)
                {
                    if (!ct.IsCancellationRequested && clientSocket.State == WebSocketState.Open)
                    {
                        _logger.LogInformation(
                            "Gemini Live upstream closed. Status={CloseStatus}, Description={CloseDescription}",
                            geminiSocket.CloseStatus,
                            geminiSocket.CloseStatusDescription);
                        await SendJsonSafeAsync(clientSocket, clientSendLock, new
                        {
                            type = "closed",
                            reason = "upstream_closed"
                        }, CancellationToken.None);
                    }
                    break;
                }

                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;

                if (root.TryGetProperty("serverContent", out var serverContent) &&
                    serverContent.ValueKind == JsonValueKind.Object)
                {
                    await HandleServerContentAsync(
                        serverContent,
                        geminiSocket,
                        clientSocket,
                        geminiSendLock,
                        clientSendLock,
                        currentUserId,
                        state,
                        ct);
                }

                if (root.TryGetProperty("toolCall", out var toolCall) &&
                    toolCall.ValueKind == JsonValueKind.Object)
                {
                    await HandleToolCallAsync(
                        toolCall,
                        geminiSocket,
                        clientSocket,
                        geminiSendLock,
                        clientSendLock,
                        currentUserId,
                        state,
                        ct);
                }

                if (root.TryGetProperty("goAway", out _))
                {
                    await SendJsonSafeAsync(clientSocket, clientSendLock, new
                    {
                        type = "notice",
                        message = "Phiên gọi Gemini Live sắp hết thời gian, bạn có thể gọi lại để tiếp tục."
                    }, ct);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Live Gemini-to-client loop encountered an error.");
        }
    }

    private async Task HandleServerContentAsync(
        JsonElement serverContent,
        ClientWebSocket geminiSocket,
        WebSocket clientSocket,
        SemaphoreSlim geminiSendLock,
        SemaphoreSlim clientSendLock,
        Guid currentUserId,
        LiveSessionState state,
        CancellationToken ct)
    {
        if (serverContent.TryGetProperty("interrupted", out var intEl) && intEl.ValueKind == JsonValueKind.True)
        {
            state.ModelSpeaking = false;
            state.AwaitingModelReply = false;
            await SendJsonSafeAsync(clientSocket, clientSendLock, new { type = "interrupted" }, ct);
        }

        if (serverContent.TryGetProperty("inputTranscription", out var inTrans) &&
            inTrans.ValueKind == JsonValueKind.Object &&
            inTrans.TryGetProperty("text", out var inTextEl) &&
            inTextEl.ValueKind == JsonValueKind.String)
        {
            var chunk = inTextEl.GetString() ?? string.Empty;
            if (!string.IsNullOrEmpty(chunk))
            {
                state.UserBuffer.Append(chunk);
                state.LastUserUtterance = state.UserBuffer.ToString().Trim();
                await SendJsonSafeAsync(clientSocket, clientSendLock, new
                {
                    type = "transcript",
                    role = "user",
                    text = chunk
                }, ct);
            }
        }

        if (serverContent.TryGetProperty("outputTranscription", out var outTrans) &&
            outTrans.ValueKind == JsonValueKind.Object &&
            outTrans.TryGetProperty("text", out var outTextEl) &&
            outTextEl.ValueKind == JsonValueKind.String)
        {
            var chunk = outTextEl.GetString() ?? string.Empty;
            if (!string.IsNullOrEmpty(chunk))
            {
                state.AiBuffer.Append(chunk);
                await SendJsonSafeAsync(clientSocket, clientSendLock, new
                {
                    type = "transcript",
                    role = "ai",
                    text = chunk
                }, ct);
            }
        }

        if (serverContent.TryGetProperty("modelTurn", out var modelTurn) &&
            modelTurn.ValueKind == JsonValueKind.Object &&
            modelTurn.TryGetProperty("parts", out var parts) &&
            parts.ValueKind == JsonValueKind.Array)
        {
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("inlineData", out var inlineData) &&
                    inlineData.ValueKind == JsonValueKind.Object)
                {
                    var mime = inlineData.TryGetProperty("mimeType", out var mimeEl) ? mimeEl.GetString() ?? string.Empty : string.Empty;
                    var data = inlineData.TryGetProperty("data", out var dataEl) ? dataEl.GetString() ?? string.Empty : string.Empty;
                    if (mime.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(data))
                    {
                        state.ModelSpeaking = true;
                        await SendJsonSafeAsync(clientSocket, clientSendLock, new
                        {
                            type = "audio",
                            mimeType = mime,
                            data
                        }, ct);
                    }
                }
            }
        }

        if (serverContent.TryGetProperty("turnComplete", out var turnEl) && turnEl.ValueKind == JsonValueKind.True)
        {
            state.ModelSpeaking = false;
            state.AwaitingModelReply = false;
            var finalUserText = state.UserBuffer.ToString().Trim();
            var effectiveUserText = !string.IsNullOrWhiteSpace(finalUserText) ? finalUserText : state.LastUserUtterance;
            var finalAiText = GeminiShAgentService.SanitizeReplyText(state.AiBuffer.ToString().Trim());
            state.UserBuffer.Clear();
            state.AiBuffer.Clear();

            // Safety net: if the native audio model answered verbally without invoking a tool for a clear action command,
            // resolve and dispatch the validated action before committing turn_complete.
            if (!state.ActionSentInTurn && !string.IsNullOrWhiteSpace(effectiveUserText))
            {
                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var dataService = scope.ServiceProvider.GetRequiredService<IShAgentDataService>();
                    var (fallbackAction, fallbackChoices, invalidate) = await TryResolveMissedLiveActionAsync(
                        dataService,
                        currentUserId,
                        effectiveUserText,
                        state.PageContext,
                        state.ClientNowIso,
                        ct);

                    if (fallbackAction is not null)
                    {
                        state.ActionSentInTurn = true;
                        _logger.LogInformation(
                            "Live safety-net dispatched missed action '{Intent}' -> '{Route}' for user utterance.",
                            fallbackAction.Intent,
                            fallbackAction.NavigatePath);
                        await SendJsonSafeAsync(clientSocket, clientSendLock, new
                        {
                            type = "ui_action",
                            action = fallbackAction,
                            invalidateQueries = invalidate
                        }, ct);
                    }
                    else if (fallbackChoices.Count > 0)
                    {
                        state.ActionSentInTurn = true;
                        await SendJsonSafeAsync(clientSocket, clientSendLock, new
                        {
                            type = "choices",
                            choices = fallbackChoices
                        }, ct);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Live missed-action safety net failed.");
                }
            }

            state.LastUserUtterance = string.Empty;
            state.CompletedTodosInTurn = false;
            state.ActionSentInTurn = false;

            await SendJsonSafeAsync(clientSocket, clientSendLock, new
            {
                type = "turn_complete",
                finalUserText = effectiveUserText,
                finalAiText
            }, ct);

            if (state.PendingContextRefresh)
            {
                state.PendingContextRefresh = false;
                await PushPageSnapshotToGeminiAsync(
                    geminiSocket,
                    geminiSendLock,
                    currentUserId,
                    state.PageContext,
                    state.ClientNowIso,
                    ct);
            }
        }
    }

    private async Task HandleToolCallAsync(
        JsonElement toolCall,
        ClientWebSocket geminiSocket,
        WebSocket clientSocket,
        SemaphoreSlim geminiSendLock,
        SemaphoreSlim clientSendLock,
        Guid currentUserId,
        LiveSessionState state,
        CancellationToken ct)
    {
        if (!toolCall.TryGetProperty("functionCalls", out var callsEl) || callsEl.ValueKind != JsonValueKind.Array)
            return;

        var calls = callsEl.EnumerateArray().ToList();
        if (calls.Count == 0)
            return;

        var toolNames = calls
            .Select(c => c.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? string.Empty : string.Empty)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToList();

        await SendJsonSafeAsync(clientSocket, clientSendLock, new
        {
            type = "tool_status",
            status = "working",
            tools = toolNames
        }, ct);

        _logger.LogInformation("Gemini Live tool call(s): {ToolNames}", string.Join(", ", toolNames));

        var responses = new List<object>();

        await using var scope = _scopeFactory.CreateAsyncScope();
        var dataService = scope.ServiceProvider.GetRequiredService<IShAgentDataService>();

        foreach (var call in calls)
        {
            var id = call.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? string.Empty : string.Empty;
            var name = call.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? string.Empty : string.Empty;
            var args = call.TryGetProperty("args", out var argsEl) && argsEl.ValueKind == JsonValueKind.Object
                ? argsEl.Clone()
                : JsonDocument.Parse("{}").RootElement;

            object result;
            try
            {
                if (string.Equals(name, "set_todos_completion", StringComparison.Ordinal))
                {
                    state.CompletedTodosInTurn = true;
                    var compOutcome = await GeminiShAgentService.ExecuteSetTodosCompletionToolAsync(
                        dataService,
                        currentUserId,
                        args,
                        state.PageContext,
                        ct);

                    if (compOutcome.Action is not null)
                    {
                        state.ActionSentInTurn = true;
                        await SendJsonSafeAsync(clientSocket, clientSendLock, new
                        {
                            type = "ui_action",
                            action = compOutcome.Action,
                            invalidateQueries = true
                        }, ct);
                    }
                    result = compOutcome.ToolPayload;
                }
                else if (string.Equals(name, "prepare_ui_action", StringComparison.Ordinal))
                {
                    var prepOutcome = await GeminiShAgentService.ExecutePrepareUiActionToolAsync(
                        dataService,
                        currentUserId,
                        args,
                        state.PageContext,
                        state.LastUserUtterance,
                        state.CompletedTodosInTurn,
                        ct);

                    if (prepOutcome.Action is not null)
                    {
                        state.ActionSentInTurn = true;
                        await SendJsonSafeAsync(clientSocket, clientSendLock, new
                        {
                            type = "ui_action",
                            action = prepOutcome.Action,
                            invalidateQueries = prepOutcome.Action.Intent == "toggle_todo"
                        }, ct);
                        result = prepOutcome.ToolPayload;
                    }
                    else if (prepOutcome.Choices.Count > 0)
                    {
                        state.ActionSentInTurn = true;
                        await SendJsonSafeAsync(clientSocket, clientSendLock, new
                        {
                            type = "choices",
                            choices = prepOutcome.Choices
                        }, ct);
                        result = prepOutcome.ToolPayload;
                    }
                    else if (!string.IsNullOrWhiteSpace(state.LastUserUtterance))
                    {
                        var (enrichedAction, enrichedChoices, invalidate) = await TryResolveMissedLiveActionAsync(
                            dataService,
                            currentUserId,
                            state.LastUserUtterance,
                            state.PageContext,
                            state.ClientNowIso,
                            ct);

                        if (enrichedAction is not null)
                        {
                            state.ActionSentInTurn = true;
                            await SendJsonSafeAsync(clientSocket, clientSendLock, new
                            {
                                type = "ui_action",
                                action = enrichedAction,
                                invalidateQueries = invalidate
                            }, ct);
                            result = new
                            {
                                ok = true,
                                actionType = enrichedAction.Type,
                                intent = enrichedAction.Intent,
                                targetLabel = enrichedAction.TargetLabel,
                                missingFields = enrichedAction.MissingFields.Select(m => new { m.Field, m.Label, m.Required }).ToList()
                            };
                        }
                        else if (enrichedChoices.Count > 0)
                        {
                            state.ActionSentInTurn = true;
                            await SendJsonSafeAsync(clientSocket, clientSendLock, new
                            {
                                type = "choices",
                                choices = enrichedChoices
                            }, ct);
                            result = new
                            {
                                ok = false,
                                needsSelection = true,
                                availableOptions = enrichedChoices.Select(c => c.Label).ToList()
                            };
                        }
                        else
                        {
                            result = prepOutcome.ToolPayload;
                        }
                    }
                    else
                    {
                        result = prepOutcome.ToolPayload;
                    }
                }
                else
                {
                    result = await dataService.ExecuteReadToolAsync(
                        currentUserId,
                        name,
                        args,
                        state.PageContext,
                        ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Live tool call '{ToolName}' failed.", name);
                result = new { ok = false, error = "Không thể thực hiện truy vấn lúc này." };
            }

            responses.Add(new
            {
                id,
                name,
                response = new { result }
            });
        }

        state.AwaitingModelReply = true;
        await SendJsonSafeAsync(geminiSocket, geminiSendLock, new
        {
            toolResponse = new
            {
                functionResponses = responses
            }
        }, ct);
    }

    public static async Task<(ShAgentUiAction? Action, List<ShAgentChoiceOption> Choices, bool InvalidateQueries)> TryResolveMissedLiveActionAsync(
        IShAgentDataService dataService,
        Guid currentUserId,
        string userUtterance,
        ShAgentPageContext? pageContext,
        string? clientNowIso,
        CancellationToken ct)
    {
        var message = (userUtterance ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(message))
            return (null, [], false);

        if (GeminiShAgentService.IsCrossUserOrSecretProbe(message) ||
            GeminiShAgentService.IsDisallowedDeleteCommand(message) ||
            GeminiShAgentService.IsOffTopicRequest(message) ||
            GeminiShAgentService.IsOfflineReadQuestion(message))
        {
            return (null, [], false);
        }

        var draftReq = await dataService.BuildScopedVoiceDraftContextAsync(
            currentUserId,
            message,
            pageContext,
            clientNowIso,
            ct);

        var parsed = VoiceDraftFallbackParser.Parse(draftReq);
        if (parsed.Intent == "toggle_todo")
        {
            GeminiShAgentService.SanitizeDraftTextFields(parsed.Draft);
            var (ids, titles) = GeminiShAgentService.ExtractTodoCompletionTargets(parsed.Draft);
            var isCompleted = parsed.Draft.TodoCompleteAction ?? true;
            var compRes = await dataService.SetTodosCompletionAsync(
                currentUserId,
                ids,
                titles,
                parsed.Draft.TargetId,
                isCompleted,
                pageContext,
                ct);

            if (compRes.UpdatedTodos.Count > 0)
            {
                var action = GeminiShAgentService.BuildTodoCompletionAction(compRes, isCompleted, parsed.Draft);
                return (action, [], true);
            }

            return (null, [], false);
        }

        if (parsed.Intent == "unknown" ||
            parsed.Intent == "unsupported" ||
            !GeminiShAgentService.IsAllowedDraftIntent(parsed.Intent))
        {
            return (null, [], false);
        }

        GeminiShAgentService.SanitizeDraftTextFields(parsed.Draft);
        var validation = await dataService.ValidateOwnedOrAccessibleTargetAsync(
            currentUserId,
            parsed.Intent,
            parsed.Draft,
            pageContext,
            ct);

        if (!validation.IsValid)
        {
            var choices = GeminiShAgentService.BuildFollowUpChoices(message, validation);
            return (null, choices, false);
        }

        var route = GeminiShAgentService.ResolveSafeRoute(parsed.Intent, parsed.Draft);
        if (string.IsNullOrWhiteSpace(route))
            return (null, [], false);

        var uiAction = new ShAgentUiAction
        {
            Type = GeminiShAgentService.ClassifyUiActionType(parsed.Intent),
            Intent = parsed.Intent,
            NavigatePath = route,
            Draft = parsed.Draft,
            MissingFields = parsed.MissingFields,
            TargetLabel = validation.TargetLabel ?? parsed.Draft.TargetName
        };

        return (uiAction, [], false);
    }

    private async Task PushPageSnapshotToGeminiAsync(
        ClientWebSocket geminiSocket,
        SemaphoreSlim geminiSendLock,
        Guid currentUserId,
        ShAgentPageContext? pageContext,
        string? clientNowIso,
        CancellationToken ct)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var dataService = scope.ServiceProvider.GetRequiredService<IShAgentDataService>();
            var snapshot = await dataService.GetPageSnapshotAsync(currentUserId, pageContext, ct);
            var effectiveNow = string.IsNullOrWhiteSpace(clientNowIso)
                ? DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).ToString("O")
                : clientNowIso;

            var envelope = JsonSerializer.Serialize(new
            {
                clientNowIso = effectiveNow,
                inputMode = "voice_live",
                currentPageSnapshot = snapshot
            }, CamelJsonOptions);

            await SendJsonSafeAsync(geminiSocket, geminiSendLock, new
            {
                clientContent = new
                {
                    turns = new[]
                    {
                        new
                        {
                            role = "user",
                            parts = new[] { new { text = $"[NGỮ CẢNH HỆ THỐNG HIỆN TẠI]\n{envelope}" } }
                        }
                    },
                    turnComplete = false
                }
            }, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to push page snapshot to Gemini Live session.");
        }
    }

    private static async Task<string?> ReceiveFullMessageAsync(WebSocket socket, CancellationToken ct)
    {
        var buffer = new byte[16 * 1024];
        using var ms = new MemoryStream();

        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close)
                return null;

            if (result.Count > 0)
            {
                if (ms.Length + result.Count > MaxWebSocketMessageBytes)
                    throw new InvalidOperationException("WebSocket message exceeded maximum allowed size.");
                ms.Write(buffer, 0, result.Count);
            }

            if (result.EndOfMessage)
                break;
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static async Task SendJsonSafeAsync(
        WebSocket socket,
        SemaphoreSlim sendLock,
        object payload,
        CancellationToken ct)
    {
        if (socket.State != WebSocketState.Open)
            return;

        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, CamelJsonOptions);
        await sendLock.WaitAsync(ct);
        try
        {
            if (socket.State == WebSocketState.Open)
            {
                await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct);
            }
        }
        finally
        {
            sendLock.Release();
        }
    }

    private static async Task CloseSafeAsync(WebSocket socket, WebSocketCloseStatus status, string description)
    {
        try
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(status, description, CancellationToken.None);
            }
        }
        catch
        {
            // Ignore close errors on already aborted sockets
        }
    }

    private void PruneExpiredTickets()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var kvp in _tickets)
        {
            if (kvp.Value.ExpiresAt < now)
                _tickets.TryRemove(kvp.Key, out _);
        }
    }

    private static string CreateUrlSafeToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private sealed class LiveSessionState
    {
        public ShAgentPageContext? PageContext { get; set; }
        public string? ClientNowIso { get; set; }
        public string LastUserUtterance { get; set; } = string.Empty;
        public StringBuilder UserBuffer { get; } = new();
        public StringBuilder AiBuffer { get; } = new();
        public bool ModelSpeaking { get; set; }
        public bool AwaitingModelReply { get; set; }
        public bool ActionSentInTurn { get; set; }
        public bool PendingContextRefresh { get; set; }
        public bool CompletedTodosInTurn { get; set; }
    }
}
