using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Application.Services.Ai;

namespace SharedNote.Infrastructure.Services;

/// <summary>Hybrid Gemini voice-to-draft parser with deterministic Vietnamese fallback.</summary>
public sealed class GeminiVoiceDraftService : IVoiceDraftService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private const string SystemPrompt = """
        Bạn là trợ lý bóc tách câu lệnh giọng nói tiếng Việt cho ứng dụng SharedNote.
        NHIỆM VỤ: Chỉ phân tích câu nói của người dùng thành bản nháp JSON để người dùng xem trước và tự bấm xác nhận.
        QUY TẮC TUYỆT ĐỐI:
        1. KHÔNG BAO GIỜ tự đoán, suy diễn hoặc điền giá trị mặc định cho các trường người dùng KHÔNG nói ra. Nếu không nhắc tới, bắt buộc để null.
        2. Nếu người dùng nói email kiểu tiếng Việt (ví dụ "a còng" -> "@", "chấm" -> "."), chuẩn hóa riêng trường shareUsernameOrEmail, KHÔNG thay đổi nội dung thật.
        3. intent chỉ được là một trong: "create_note", "create_wallet", "share_note", "share_wallet", "unknown".
        4. Với "share_note": notePermission là 1 (Viewer/xem), 2 (Commenter/bình luận), 3 (Editor/chỉnh sửa), hoặc null nếu không nói rõ.
        5. Với "share_wallet": walletRole là 2 (Editor/chỉnh sửa), 3 (Viewer/chỉ xem), hoặc null nếu không nói rõ.
        6. Chỉ chọn targetId từ danh sách notes/wallets được cung cấp khi tên khớp rõ ràng hoặc ngữ cảnh currentPath khớp. Nếu không chắc chắn, để targetId = null.
        7. Trả về đúng JSON theo schema:
        {
          "intent": "create_note|create_wallet|share_note|share_wallet|unknown",
          "summary": "Tóm tắt ngắn tiếng Việt",
          "draft": {
            "noteTitle": string|null,
            "noteContent": string|null,
            "noteColor": string|null,
            "noteExpiresAt": string|null,
            "hasRecurringReminder": boolean|null,
            "recurrenceUnit": "day"|"month"|"year"|null,
            "recurrenceInterval": number|null,
            "recurrenceAt": string|null,
            "walletName": string|null,
            "walletType": string|null,
            "walletCurrency": string|null,
            "walletInitialBalance": number|null,
            "walletAllowNegativeBalance": boolean|null,
            "walletMonthlyBudget": number|null,
            "walletDescription": string|null,
            "targetType": "note"|"wallet"|null,
            "targetId": string|null,
            "targetName": string|null,
            "shareUsernameOrEmail": string|null,
            "notePermission": 1|2|3|null,
            "walletRole": 2|3|null
          },
          "warnings": [string]
        }
        """;

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiVoiceDraftService> _logger;

    public GeminiVoiceDraftService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GeminiVoiceDraftService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<VoiceDraftResponse> ParseAsync(
        VoiceDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var transcript = (request.Transcript ?? string.Empty).Trim();
        var apiKey = _configuration["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) ||
            apiKey.StartsWith("SET_VIA_", StringComparison.OrdinalIgnoreCase))
        {
            return VoiceDraftFallbackParser.Parse(request);
        }

        var model = _configuration["AI:Model"];
        if (string.IsNullOrWhiteSpace(model))
            model = "gemini-2.5-flash";

        try
        {
            var contextPayload = JsonSerializer.Serialize(new
            {
                transcript,
                currentPath = request.CurrentPath,
                notes = request.Notes?.Select(x => new { x.Id, x.Name, x.CanManage }),
                wallets = request.Wallets?.Select(x => new { x.Id, x.Name, x.CanManage })
            });

            var body = new
            {
                system_instruction = new
                {
                    parts = new[] { new { text = SystemPrompt } }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = contextPayload } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1,
                    responseMimeType = "application/json"
                }
            };

            var endpoint = $"v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(apiKey)}";
            using var response = await _httpClient.PostAsJsonAsync(endpoint, body, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Gemini voice-draft API returned {StatusCode}; using local fallback.", (int)response.StatusCode);
                return WithFallbackNotice(VoiceDraftFallbackParser.Parse(request));
            }

            var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var textJson = ExtractCandidateText(rawJson);
            if (string.IsNullOrWhiteSpace(textJson))
                return WithFallbackNotice(VoiceDraftFallbackParser.Parse(request));

            var parsed = JsonSerializer.Deserialize<GeminiParsedPayload>(StripCodeFences(textJson), JsonOptions);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.Intent))
                return WithFallbackNotice(VoiceDraftFallbackParser.Parse(request));

            var draft = parsed.Draft ?? new VoiceDraftPayload();
            var warnings = parsed.Warnings?.Where(w => !string.IsNullOrWhiteSpace(w)).ToList() ?? [];

            if (parsed.Intent == "share_note")
            {
                draft.TargetType = "note";
                VoiceDraftFallbackParser.ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings);
            }
            else if (parsed.Intent == "share_wallet")
            {
                draft.TargetType = "wallet";
                VoiceDraftFallbackParser.ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings);
            }

            var missing = VoiceDraftFallbackParser.BuildMissingFields(parsed.Intent, draft, warnings);
            return new VoiceDraftResponse
            {
                Intent = parsed.Intent,
                Transcript = transcript,
                Source = "gemini",
                Summary = string.IsNullOrWhiteSpace(parsed.Summary) ? $"Bản nháp ({parsed.Intent})" : parsed.Summary,
                Draft = draft,
                MissingFields = missing,
                Warnings = warnings
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Gemini voice-draft parsing failed; using deterministic fallback.");
            return WithFallbackNotice(VoiceDraftFallbackParser.Parse(request));
        }
    }

    private static VoiceDraftResponse WithFallbackNotice(VoiceDraftResponse fallback)
    {
        var warnings = new List<string>(fallback.Warnings)
        {
            "Không kết nối được Gemini AI, đã tự động chuyển sang bộ phân tích tiếng Việt nội bộ."
        };
        return new VoiceDraftResponse
        {
            Intent = fallback.Intent,
            Transcript = fallback.Transcript,
            Source = fallback.Source,
            Summary = fallback.Summary,
            Draft = fallback.Draft,
            MissingFields = fallback.MissingFields,
            Warnings = warnings
        };
    }

    private static string? ExtractCandidateText(string responseJson)
    {
        using var doc = JsonDocument.Parse(responseJson);
        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.GetArrayLength() == 0)
            return null;

        var first = candidates[0];
        if (!first.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.GetArrayLength() == 0)
            return null;

        return parts[0].TryGetProperty("text", out var text) ? text.GetString() : null;
    }

    private static string StripCodeFences(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
            return trimmed;

        var firstNewLine = trimmed.IndexOf('\n');
        var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
        if (firstNewLine >= 0 && lastFence > firstNewLine)
            return trimmed[(firstNewLine + 1)..lastFence].Trim();

        return trimmed;
    }

    private sealed class GeminiParsedPayload
    {
        public string Intent { get; init; } = "unknown";
        public string? Summary { get; init; }
        public VoiceDraftPayload? Draft { get; init; }
        public List<string>? Warnings { get; init; }
    }
}
