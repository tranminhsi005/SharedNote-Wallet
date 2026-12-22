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
        2. KHÔNG BAO GIỜ tự bịa ngày hết hạn (noteExpiresAt, todoDueDate) trong quá khứ. Chỉ điền ISO datetime (múi giờ +07:00 hoặc UTC tương ứng với clientNowIso) nếu người dùng nói rõ ngày/giờ trong tương lai; nếu không nói rõ thì để null.
        3. Nếu người dùng nói email kiểu tiếng Việt (ví dụ "a còng" -> "@", "chấm" -> "."), chuẩn hóa riêng trường shareUsernameOrEmail, KHÔNG thay đổi nội dung thật.
        4. intent chỉ được là một trong:
           "create_note", "update_note", "share_note", "add_comment",
           "create_todo", "update_todo",
           "create_wallet", "update_wallet", "share_wallet",
           "create_transaction", "update_transaction", "create_transfer",
           "update_profile",
           "navigate", "open_note", "open_wallet", "open_todo", "find_transaction", "restore_note",
           "pin_note", "view_wallet_report",
           "unsupported", "unknown".
        5. Với "share_note": notePermission là 1 (Viewer/xem), 2 (Commenter/bình luận), 3 (Editor/chỉnh sửa), hoặc null nếu không nói rõ.
        6. Với "share_wallet": walletRole là 2 (Editor/chỉnh sửa), 3 (Viewer/chỉ xem), hoặc null nếu không nói rõ.
        7. Với "create_transaction" / "update_transaction": transactionType là 1 (Thu nhập) hoặc 2 (Chi phí), hoặc null nếu không rõ.
        8. Với "create_todo" / "update_todo": todoPriority là 1 (Thấp), 2 (Trung bình), 3 (Cao), 4 (Khẩn cấp), hoặc null nếu không nói rõ.
        9. Chỉ chọn targetId / todoId / transactionId / fromWalletId / toWalletId từ danh sách context được cung cấp khi tên khớp rõ ràng. TUYỆT ĐỐI KHÔNG tự chọn bừa một mục khác nếu tên người dùng nói không có trong danh sách; nếu không tìm thấy, hãy để null.
        10. Nếu người dùng yêu cầu XÓA, GỠ BỎ, THU HỒI quyền hoặc DỌN THÙNG RÁC (ghi chú, ví, công việc, giao dịch, bình luận, thành viên...), BẮT BUỘC trả về "intent": "unsupported", "summary": "Tôi không thể thực hiện công việc này.", "warnings": [] và toàn bộ trường trong draft là null.
        11. Với điều hướng/mở/tìm kiếm/khôi phục/cập nhật kết hợp:
            - Lệnh kép hồ sơ (ví dụ "Mở trang hồ sơ và cập nhật địa chỉ thành Tây Ninh", hoặc đọc thêm tên/ngày sinh): PHẢI chọn "update_profile" (KHÔNG chọn "navigate") và điền profileAddress, profileFullName, profileDateOfBirth (YYYY-MM-DD).
            - Lệnh kép tạo công việc (ví dụ "tạo công việc cho Ghi chú đi học là soạn tập" hoặc "mở ghi chú đi học và tạo công việc soạn tập"): PHẢI chọn "create_todo" (KHÔNG chọn "open_note"), điền targetType="note", targetId của ghi chú "Đi học", todoTitle="soạn tập".
            - Nếu người dùng đọc NHIỀU công việc một lúc (ví dụ "Mở ghi chú làm bánh và thêm công việc thứ nhất là nhồi bột công việc thứ hai là để bột nảy công việc thứ ba là nướng"): PHẢI tách thành mảng `todoItems`: `[{"title": "nhồi bột", "priority": null, "dueDate": null}, {"title": "để bột nảy", "priority": null, "dueDate": null}, {"title": "nướng", "priority": null, "dueDate": null}]` và đặt `todoTitle` bằng phần tử đầu tiên. KHÔNG gộp chung thành một chuỗi dài, KHÔNG tự đoán priority hay dueDate nếu người dùng không nói.
            - Lệnh kép giao dịch (ví dụ "mở ví 7 tháng 12 và tạo giao dịch chi ăn bánh mochi dẻo 39.000", kể cả khi nhận diện giọng nói nhầm "mợ với 7 tháng 12"): PHẢI chọn "create_transaction" (KHÔNG chọn "open_wallet"), điền targetType="wallet", targetId của ví "Ví 7/12", transactionType=2, transactionAmount=39000, transactionDescription="ăn bánh mochi dẻo".
            - "navigate": chỉ dùng khi mở thuần một trang ("/dashboard", "/notes", "/notes/trash", "/todos", "/wallets", "/notifications", "/profile", hoặc "/wallets/{targetId}/settings?tab=members|transfers|audit" để xem danh sách thành viên, chuyển tiền, lịch sử hoạt động của ví), điền navigatePath và walletSettingsTab ("members"|"transfers"|"audit") nếu là trang cài đặt/lịch sử ví.
            - "pin_note": ghim hoặc bỏ ghim ghi chú (ví dụ "ghim ghi chú sinh nhật 5", "bỏ ghim ghi chú ..."): notePinAction=true (ghim) hoặc false (bỏ ghim), targetType="note", targetName, targetId nếu khớp trong notes.
            - "view_wallet_report": xem báo cáo/thống kê thu chi theo tháng của ví (ví dụ "Xem Báo cáo thu chi theo tháng từ ngày 1 tháng 1 năm 2026 đến ngày 12 tháng 12 năm 2016"): trích xuất reportFromDate="YYYY-MM-DD", reportToDate="YYYY-MM-DD", targetType="wallet" và targetId nếu xác định được ví.
            - "open_wallet": chỉ dùng khi mở thuần một ví cụ thể (ví dụ "Mở ví 7 tháng 12").
            - "open_note": chỉ dùng khi mở thuần một ghi chú cụ thể.
            - "open_todo": mở/tìm một công việc (todoTitle, searchQuery, và todoId + targetId nếu khớp trong todos, ngược lại null).
            - "find_transaction": tìm/xem giao dịch ("tìm giao dịch gần đây nhất" -> findLatest=true, transactionId + targetId của giao dịch mới nhất trong transactions).
            - "restore_note": khôi phục ghi chú từ thùng rác (ví dụ "Mở thùng rác và khôi phục ghi chú sinh nhật năm" -> tìm trong danh sách trashNotes; đặt targetType="note", targetName, targetId nếu khớp trong trashNotes, navigatePath="/notes/trash").
        12. Trả về đúng JSON theo schema:
        {
          "intent": "...",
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
            "todoId": string|null,
            "todoTitle": string|null,
            "todoPriority": 1|2|3|4|null,
            "todoDueDate": string|null,
            "commentContent": string|null,
            "walletName": string|null,
            "walletType": string|null,
            "walletCurrency": string|null,
            "walletInitialBalance": number|null,
            "walletAllowNegativeBalance": boolean|null,
            "walletMonthlyBudget": number|null,
            "walletDescription": string|null,
            "transactionId": string|null,
            "transactionType": 1|2|null,
            "transactionAmount": number|null,
            "transactionDescription": string|null,
            "fromWalletId": string|null,
            "fromWalletName": string|null,
            "toWalletId": string|null,
            "toWalletName": string|null,
            "transferAmount": number|null,
            "transferDescription": string|null,
            "profileFullName": string|null,
            "profileAddress": string|null,
            "profileDateOfBirth": string|null,
            "targetType": "note"|"wallet"|null,
            "targetId": string|null,
            "targetName": string|null,
            "shareUsernameOrEmail": string|null,
            "notePermission": 1|2|3|null,
            "walletRole": 2|3|null,
            "navigatePath": string|null,
            "searchQuery": string|null,
            "findLatest": boolean|null,
            "notePinAction": boolean|null,
            "walletSettingsTab": "members"|"transfers"|"audit"|null,
            "reportFromDate": string|null,
            "reportToDate": string|null,
            "todoItems": [{"title": string, "priority": 1|2|3|4|null, "dueDate": string|null}]|null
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
        if (!VoiceDraftFallbackParser.IsPinNoteRequest(transcript) &&
            VoiceDraftFallbackParser.IsDeleteRequest(transcript))
        {
            return CreateUnsupportedResponse(transcript, "fallback");
        }

        var apiKey = _configuration["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) ||
            apiKey.StartsWith("SET_VIA_", StringComparison.OrdinalIgnoreCase))
        {
            return VoiceDraftFallbackParser.Parse(request);
        }

        var model = GeminiGenerationConfigBuilder.ResolveModel(_configuration);

        try
        {
            var body = BuildRequestBody(request, transcript, model, _configuration["AI:ThinkingLevel"]);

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

            if (string.Equals(parsed.Intent, "unsupported", StringComparison.OrdinalIgnoreCase))
                return CreateUnsupportedResponse(transcript, "gemini");

            var intent = parsed.Intent;
            var draft = parsed.Draft ?? new VoiceDraftPayload();
            var warnings = parsed.Warnings?.Where(w => !string.IsNullOrWhiteSpace(w)).ToList() ?? [];

            if (string.Equals(intent, "create_note", StringComparison.OrdinalIgnoreCase) &&
                VoiceDraftFallbackParser.IsPinNoteRequest(transcript))
            {
                intent = "pin_note";
            }

            if (string.Equals(intent, "navigate", StringComparison.OrdinalIgnoreCase) &&
                VoiceDraftFallbackParser.HasProfileUpdateCue(transcript))
            {
                intent = "update_profile";
            }

            if (intent is "open_wallet" or "open_note" or "navigate")
            {
                var fallbackIntent = VoiceDraftFallbackParser.DetectIntent(transcript, request.CurrentPath);
                if (fallbackIntent is "create_transaction" or "create_todo" or "create_transfer" or "share_note" or "share_wallet" or "pin_note" or "view_wallet_report")
                {
                    intent = fallbackIntent;
                }
            }

            EnrichDraftFromTranscript(intent, transcript, draft, request, warnings);

            ResolveContextForIntent(intent, draft, request, warnings);

            var missing = VoiceDraftFallbackParser.BuildMissingFields(intent, draft, warnings);
            var isReadLookup = intent is "open_wallet" or "open_note" or "open_todo" or "find_transaction" or "restore_note" or "pin_note" or "view_wallet_report";
            var summary = isReadLookup || (intent == "create_todo" && draft.TodoItems is { Count: > 1 })
                ? VoiceDraftFallbackParser.BuildSummary(intent, draft)
                : (string.IsNullOrWhiteSpace(parsed.Summary) ? $"Bản nháp ({intent})" : parsed.Summary);

            return new VoiceDraftResponse
            {
                Intent = intent,
                Transcript = transcript,
                Source = "gemini",
                Summary = summary,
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

    private static VoiceDraftResponse CreateUnsupportedResponse(string transcript, string source) => new()
    {
        Intent = "unsupported",
        Transcript = transcript,
        Source = source,
        Summary = VoiceDraftFallbackParser.UnsupportedActionMessage,
        Draft = new VoiceDraftPayload(),
        MissingFields = [],
        Warnings = []
    };

    private static object BuildRequestBody(
        VoiceDraftRequest request,
        string transcript,
        string model,
        string? thinkingLevel)
    {
        var contextPayload = JsonSerializer.Serialize(new
        {
            transcript,
            clientNowIso = string.IsNullOrWhiteSpace(request.ClientNowIso)
                ? DateTime.UtcNow.ToString("O")
                : request.ClientNowIso,
            currentPath = request.CurrentPath,
            notes = request.Notes?.Select(x => new { x.Id, x.Name, x.CanManage }),
            trashNotes = request.TrashNotes?.Select(x => new { x.Id, x.Name }),
            wallets = request.Wallets?.Select(x => new { x.Id, x.Name, x.CanManage }),
            todos = request.Todos?.Select(x => new { x.Id, x.NoteId, x.Title }),
            transactions = request.Transactions?.Select(x => new { x.Id, x.WalletId, x.Description, x.Amount, x.Type, x.TransactionDate }),
            comments = request.Comments?.Select(x => new { x.Id, x.NoteId, x.Content })
        });

        return new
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
            generationConfig = GeminiGenerationConfigBuilder.Build(
                model,
                thinkingLevel,
                temperature: 0.1,
                responseMimeType: "application/json")
        };
    }

    private static void EnrichDraftFromTranscript(
        string intent,
        string transcript,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        switch (intent.ToLowerInvariant())
        {
            case "update_profile":
                VoiceDraftFallbackParser.ExtractUpdateProfile(transcript, draft);
                break;
            case "update_note":
                VoiceDraftFallbackParser.ExtractUpdateNote(transcript, draft, request, warnings);
                break;
            case "update_wallet":
                VoiceDraftFallbackParser.ExtractUpdateWallet(transcript, draft, request, warnings);
                break;
            case "update_comment":
                VoiceDraftFallbackParser.ExtractUpdateComment(transcript, draft, request, warnings);
                break;
            case "create_todo":
                VoiceDraftFallbackParser.ExtractCreateTodo(transcript, draft, request, warnings);
                break;
            case "update_todo":
                VoiceDraftFallbackParser.ExtractUpdateTodo(transcript, draft, request, warnings);
                break;
            case "filter_todos":
                VoiceDraftFallbackParser.ExtractFilterTodos(transcript, draft, request, warnings);
                break;
            case "create_transaction":
                VoiceDraftFallbackParser.ExtractCreateTransaction(transcript, draft, request, warnings);
                break;
            case "pin_note":
                VoiceDraftFallbackParser.ExtractPinNote(transcript, draft, request, warnings);
                break;
            case "view_wallet_report":
                VoiceDraftFallbackParser.ExtractWalletReport(transcript, draft, request, warnings);
                break;
            case "navigate" when string.IsNullOrWhiteSpace(draft.NavigatePath):
                VoiceDraftFallbackParser.ExtractNavigate(transcript, draft, request, warnings);
                break;
        }
    }

    private static void ResolveContextForIntent(
        string intent,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        switch (intent)
        {
            case "share_note":
                draft.TargetType = "note";
                VoiceDraftFallbackParser.ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: true);
                break;
            case "update_note":
            case "add_comment":
            case "update_comment":
            case "create_todo":
            case "update_todo":
                draft.TargetType = "note";
                VoiceDraftFallbackParser.ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false);
                break;
            case "filter_todos":
                draft.NavigatePath = "/todos";
                break;
            case "share_wallet":
            case "update_wallet":
                draft.TargetType = "wallet";
                VoiceDraftFallbackParser.ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: true);
                break;
            case "create_transaction":
            case "update_transaction":
            case "create_transfer":
                draft.TargetType = "wallet";
                VoiceDraftFallbackParser.ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: false);
                if (intent == "create_transfer" && draft.TargetId.HasValue && !draft.FromWalletId.HasValue)
                {
                    draft.FromWalletId = draft.TargetId;
                    draft.FromWalletName = draft.TargetName;
                }
                break;
            case "open_note":
                draft.TargetType = "note";
                VoiceDraftFallbackParser.ResolveTargetFromContext("note", draft, null, request.Notes, warnings, requireManage: false, preferBestMatch: true);
                break;
            case "open_wallet":
                draft.TargetType = "wallet";
                VoiceDraftFallbackParser.ResolveTargetFromContext("wallet", draft, null, request.Wallets, warnings, requireManage: false, preferBestMatch: true);
                break;
            case "open_todo":
                draft.TargetType = "note";
                VoiceDraftFallbackParser.ResolveTodoFromContext(draft, request.Todos, request.Notes, warnings);
                break;
            case "find_transaction":
                draft.TargetType = "wallet";
                VoiceDraftFallbackParser.ResolveTransactionFromContext(draft, request, warnings);
                break;
            case "restore_note":
                draft.TargetType = "note";
                VoiceDraftFallbackParser.ResolveTrashNoteFromContext(draft, request.TrashNotes, warnings);
                break;
            case "pin_note":
                draft.TargetType = "note";
                VoiceDraftFallbackParser.ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false, preferBestMatch: true);
                if (draft.TargetId.HasValue)
                    draft.NavigatePath = "/notes";
                break;
            case "view_wallet_report":
                draft.TargetType = "wallet";
                VoiceDraftFallbackParser.ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: false, preferBestMatch: true);
                break;
            case "navigate":
                if (!string.IsNullOrWhiteSpace(draft.WalletSettingsTab) && draft.TargetId.HasValue)
                    draft.NavigatePath = $"/wallets/{draft.TargetId.Value}/settings?tab={draft.WalletSettingsTab}";
                else if (string.IsNullOrWhiteSpace(draft.NavigatePath) && draft.TargetId.HasValue)
                    draft.NavigatePath = draft.TargetType == "wallet" ? $"/wallets/{draft.TargetId.Value}" : $"/notes/{draft.TargetId.Value}";
                break;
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

        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("thought", out var thoughtEl) && thoughtEl.ValueKind == JsonValueKind.True)
                continue;

            if (part.TryGetProperty("text", out var text))
            {
                var value = text.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
        }

        return null;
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
