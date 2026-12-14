using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SharedNote.Application.DTOs.Ai;

namespace SharedNote.Application.Services.Ai;

/// <summary>Deterministic Vietnamese NLU fallback that never guesses unspoken fields.</summary>
public static class VoiceDraftFallbackParser
{
    private static readonly Regex SharePhraseRegex = new(
        @"(chia sẻ|share|mời|thêm thành viên)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WalletWordRegex = new(
        @"\b(ví|quỹ|wallet)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NoteWordRegex = new(
        @"\b(ghi chú|note)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CreateWalletRegex = new(
        @"(tạo|thêm|mở)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(ví|quỹ|wallet)\b|\bví mới\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CreateNoteRegex = new(
        @"(tạo|thêm|viết|lưu)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(ghi chú|note)\b|\b(ghi chú|note)\s+mới\b|\bghi chú\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex EmailRegex = new(
        @"[\w.+-]+@[\w-]+(?:\.[\w-]+)+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static VoiceDraftResponse Parse(VoiceDraftRequest request)
    {
        var transcript = (request.Transcript ?? string.Empty).Trim();
        var warnings = new List<string>();
        var draft = new VoiceDraftPayload();

        var intent = DetectIntent(transcript, request.CurrentPath);

        switch (intent)
        {
            case "create_note":
                ExtractCreateNote(transcript, draft);
                break;
            case "create_wallet":
                ExtractCreateWallet(transcript, draft);
                break;
            case "share_note":
                draft.TargetType = "note";
                ExtractShare(transcript, isWallet: false, draft, request, warnings);
                break;
            case "share_wallet":
                draft.TargetType = "wallet";
                ExtractShare(transcript, isWallet: true, draft, request, warnings);
                break;
            default:
                warnings.Add(
                    "Chưa nhận diện rõ thao tác. Hãy thử: \"Tạo ghi chú ...\", \"Tạo ví ...\", \"Chia sẻ ghi chú ... cho ...\" hoặc \"Chia sẻ ví ... cho ...\".");
                break;
        }

        var missing = BuildMissingFields(intent, draft, warnings);
        return new VoiceDraftResponse
        {
            Intent = intent,
            Transcript = transcript,
            Source = "fallback",
            Summary = BuildSummary(intent, draft),
            Draft = draft,
            MissingFields = missing,
            Warnings = warnings
        };
    }

    public static string DetectIntent(string transcript, string? currentPath)
    {
        var hasShare = SharePhraseRegex.IsMatch(transcript);
        var hasWalletWord = WalletWordRegex.IsMatch(transcript);
        var hasNoteWord = NoteWordRegex.IsMatch(transcript);

        if (hasShare)
        {
            if (hasWalletWord && !hasNoteWord)
                return "share_wallet";
            if (hasNoteWord && !hasWalletWord)
                return "share_note";
            if (!string.IsNullOrWhiteSpace(currentPath))
            {
                if (currentPath.StartsWith("/wallets/", StringComparison.OrdinalIgnoreCase))
                    return "share_wallet";
                if (currentPath.StartsWith("/notes/", StringComparison.OrdinalIgnoreCase))
                    return "share_note";
            }
            return hasWalletWord ? "share_wallet" : "share_note";
        }

        if (CreateWalletRegex.IsMatch(transcript))
            return "create_wallet";

        if (CreateNoteRegex.IsMatch(transcript))
            return "create_note";

        return "unknown";
    }

    private static void ExtractCreateNote(string text, VoiceDraftPayload draft)
    {
        // Strip leading conversational filler
        var body = Regex.Replace(
            text,
            @"^(?:hãy\s+|làm ơn\s+|giúp\s+(?:tôi|mình)\s+)?(?:tạo|thêm|viết|lưu)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(?:ghi chú|note)(?:\s+mới)?\s*",
            string.Empty,
            RegexOptions.IgnoreCase).Trim();

        // Optional color spoken explicitly
        var colorMap = new (string Pattern, string Hex)[]
        {
            (@"màu\s+(?:xanh\s*chuối|lime)", "#C6FF3D"),
            (@"màu\s+(?:xanh\s*lá|lục)", "#34D399"),
            (@"màu\s+(?:xanh\s*dương|xanh\s*biển|xanh)", "#38BDF8"),
            (@"màu\s+đỏ", "#F87171"),
            (@"màu\s+vàng", "#FBBF24"),
            (@"màu\s+tím", "#A78BFA"),
        };
        foreach (var (pattern, hex) in colorMap)
        {
            var m = Regex.Match(body, @"(?:,?\s*(?:với\s+)?" + pattern + @")", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                draft.NoteColor = hex;
                body = (body[..m.Index] + " " + body[(m.Index + m.Length)..]).Trim();
                break;
            }
        }

        if (Regex.IsMatch(body, @"\b(nhắc\s*nhở\s*định\s*kỳ|nhắc\s*định\s*kỳ|lặp\s*lại)\b", RegexOptions.IgnoreCase))
        {
            draft.HasRecurringReminder = true;
            body = Regex.Replace(body, @",?\s*\b(nhắc\s*nhở\s*định\s*kỳ|nhắc\s*định\s*kỳ|lặp\s*lại)\b", string.Empty, RegexOptions.IgnoreCase).Trim();
        }

        // Split title and content explicitly if user spoke content marker
        var splitMatch = Regex.Match(
            body,
            @"(?:^|\s)(?:tiêu\s*đề\s*(?:là|:)?\s*)?(?<title>.+?)\s*(?:,?\s*(?:với\s+)?(?:nội\s*dung|chi\s*tiết)\s*(?:là|:)?\s*(?<content>.+))$",
            RegexOptions.IgnoreCase);

        if (splitMatch.Success)
        {
            draft.NoteTitle = CleanPhrase(splitMatch.Groups["title"].Value);
            draft.NoteContent = CleanPhrase(splitMatch.Groups["content"].Value);
        }
        else
        {
            var titleOnly = Regex.Replace(body, @"^(?:có\s+)?tiêu\s*đề\s*(?:là|:)?\s*", string.Empty, RegexOptions.IgnoreCase);
            titleOnly = CleanPhrase(titleOnly);
            if (!string.IsNullOrWhiteSpace(titleOnly))
                draft.NoteTitle = titleOnly;
        }
    }

    private static void ExtractCreateWallet(string text, VoiceDraftPayload draft)
    {
        var lower = text.ToLowerInvariant();

        // Currency ONLY when spoken
        if (Regex.IsMatch(lower, @"\b(usd|đô\s*la|đô)\b"))
            draft.WalletCurrency = "USD";
        else if (Regex.IsMatch(lower, @"\b(eur|euro)\b"))
            draft.WalletCurrency = "EUR";
        else if (Regex.IsMatch(lower, @"\b(vnd|vnđ|việt\s*nam\s*đồng|đồng)\b"))
            draft.WalletCurrency = "VND";

        // Type ONLY when spoken
        if (Regex.IsMatch(lower, @"\b(personal|cá\s*nhân)\b"))
            draft.WalletType = "Personal";
        else if (Regex.IsMatch(lower, @"\b(shared|chia\s*sẻ|nhóm|chung|gia\s*đình)\b") &&
                 Regex.IsMatch(lower, @"loại\s*(?:ví)?\s*(?:là\s*)?(shared|chia\s*sẻ|nhóm|chung)"))
            draft.WalletType = "Shared";
        else if (Regex.IsMatch(lower, @"\b(tiền\s*mặt|cash)\b"))
            draft.WalletType = "Cash";
        else if (Regex.IsMatch(lower, @"\b(ngân\s*hàng|bank|thẻ)\b"))
            draft.WalletType = "Bank";

        // Negative balance flag ONLY when explicitly spoken
        if (Regex.IsMatch(lower, @"không\s+cho\s+phép\s+(?:số\s+dư\s+)?âm"))
            draft.WalletAllowNegativeBalance = false;
        else if (Regex.IsMatch(lower, @"cho\s+phép\s+(?:số\s+dư\s+)?âm"))
            draft.WalletAllowNegativeBalance = true;

        // Initial balance
        var balMatch = Regex.Match(
            text,
            @"số\s*dư(?:\s*ban\s*đầu)?(?:\s*là)?\s*(?<num>[\d.,]+\s*(?:triệu|tr|nghìn|ngàn|k|tỷ)?)",
            RegexOptions.IgnoreCase);
        if (balMatch.Success)
            draft.WalletInitialBalance = ParseVietnameseAmount(balMatch.Groups["num"].Value);

        // Monthly budget
        var budMatch = Regex.Match(
            text,
            @"ngân\s*sách(?:\s*(?:hàng\s*)?tháng)?(?:\s*là)?\s*(?<num>[\d.,]+\s*(?:triệu|tr|nghìn|ngàn|k|tỷ)?)",
            RegexOptions.IgnoreCase);
        if (budMatch.Success)
            draft.WalletMonthlyBudget = ParseVietnameseAmount(budMatch.Groups["num"].Value);

        // Description
        var descMatch = Regex.Match(
            text,
            @"mô\s*tả(?:\s*là|:)?\s*(?<desc>.+?)(?=\s*(?:,?\s*(?:số\s*dư|loại|tiền\s*tệ|đơn\s*vị|ngân\s*sách|cho\s*phép|$)))",
            RegexOptions.IgnoreCase);
        if (descMatch.Success)
            draft.WalletDescription = CleanPhrase(descMatch.Groups["desc"].Value);

        // Wallet name: between create-wallet phrase (or "tên ví") and first field marker
        var nameMatch = Regex.Match(
            text,
            @"(?:tên\s*(?:ví)?\s*(?:là|:)?|(?:tạo|thêm|mở)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(?:ví|quỹ|wallet)(?:\s+mới)?)\s+(?<name>.+?)(?=\s*(?:,?\s*(?:với\s+)?(?:số\s*dư|loại\s*ví|tiền\s*tệ|đơn\s*vị|ngân\s*sách|mô\s*tả|cho\s*phép|không\s*cho\s*phép|$)))",
            RegexOptions.IgnoreCase);
        if (nameMatch.Success)
        {
            var candidate = CleanPhrase(nameMatch.Groups["name"].Value);
            // Guard against picking up a trailing currency word as the entire wallet name
            if (!string.IsNullOrWhiteSpace(candidate) &&
                !Regex.IsMatch(candidate, @"^(vnd|vnđ|usd|eur|đồng)$", RegexOptions.IgnoreCase))
            {
                draft.WalletName = candidate;
            }
        }
    }

    private static void ExtractShare(
        string text,
        bool isWallet,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        // 1. Permission / Role (NEVER guessed if unspoken)
        var lower = text.ToLowerInvariant();
        if (isWallet)
        {
            if (Regex.IsMatch(lower, @"\b(editor|chỉnh\s*sửa|được\s*sửa|quyền\s*sửa)\b"))
                draft.WalletRole = 2;
            else if (Regex.IsMatch(lower, @"\b(viewer|chỉ\s*xem|quyền\s*xem)\b"))
                draft.WalletRole = 3;
        }
        else
        {
            if (Regex.IsMatch(lower, @"\b(editor|chỉnh\s*sửa|được\s*sửa|quyền\s*sửa)\b"))
                draft.NotePermission = 3;
            else if (Regex.IsMatch(lower, @"\b(commenter|bình\s*luận|nhận\s*xét)\b"))
                draft.NotePermission = 2;
            else if (Regex.IsMatch(lower, @"\b(viewer|chỉ\s*xem|quyền\s*xem)\b"))
                draft.NotePermission = 1;
        }

        // 2. Spoken email normalization ONLY on candidate string (transcript stays verbatim)
        var normalizedForEmail = NormalizeSpokenEmail(text);
        var emailMatch = EmailRegex.Match(normalizedForEmail);
        if (emailMatch.Success)
        {
            draft.ShareUsernameOrEmail = emailMatch.Value.Trim();
        }
        else
        {
            var userMatch = Regex.Match(
                text,
                @"(?:cho|tới|với|người\s*dùng|tài\s*khoản|username|email)\s+(?<user>[^\s,;]+)",
                RegexOptions.IgnoreCase);
            if (userMatch.Success)
            {
                var candidate = userMatch.Groups["user"].Value.Trim('.', ',', ';', ':');
                if (!Regex.IsMatch(candidate, @"^(quyền|vai|người|ai|bạn|này)$", RegexOptions.IgnoreCase))
                    draft.ShareUsernameOrEmail = candidate;
            }
        }

        // 3. Spoken target name before "cho/tới/với"
        var targetMatch = Regex.Match(
            text,
            @"(?:chia\s*sẻ|share|mời(?:\s+vào)?)\s+(?:ghi\s*chú|note|ví|quỹ|wallet)\s+(?<target>.+?)(?=\s+(?:cho|tới|với|email|username|quyền|vai\s*trò|$))",
            RegexOptions.IgnoreCase);

        if (targetMatch.Success)
        {
            var spokenTarget = CleanPhrase(targetMatch.Groups["target"].Value);
            if (!string.IsNullOrWhiteSpace(spokenTarget) &&
                !Regex.IsMatch(spokenTarget, @"^(này|hiện\s*tại|đang\s*mở)$", RegexOptions.IgnoreCase))
            {
                draft.TargetName = spokenTarget;
            }
        }

        var items = isWallet ? request.Wallets : request.Notes;
        ResolveTargetFromContext(isWallet ? "wallet" : "note", draft, request.CurrentPath, items, warnings);
    }

    public static void ResolveTargetFromContext(
        string targetType,
        VoiceDraftPayload draft,
        string? currentPath,
        List<VoiceDraftTargetItem>? items,
        List<string> warnings)
    {
        if (items is null || items.Count == 0)
            return;

        // If already resolved and valid, verify manage permission
        if (draft.TargetId.HasValue)
        {
            var existing = items.FirstOrDefault(x => x.Id == draft.TargetId.Value);
            if (existing is not null)
            {
                if (!existing.CanManage)
                {
                    warnings.Add($"Bạn không có quyền chia sẻ \"{existing.Name}\" (không phải chủ sở hữu).");
                    draft.TargetId = null;
                }
                else
                {
                    draft.TargetName = existing.Name;
                }
            }
            return;
        }

        // Match by spoken TargetName (diacritic-insensitive)
        if (!string.IsNullOrWhiteSpace(draft.TargetName))
        {
            var normTarget = RemoveDiacritics(draft.TargetName);
            var exact = items.Where(x => RemoveDiacritics(x.Name).Equals(normTarget, StringComparison.OrdinalIgnoreCase)).ToList();
            var candidates = exact.Count > 0
                ? exact
                : items.Where(x => RemoveDiacritics(x.Name).Contains(normTarget, StringComparison.OrdinalIgnoreCase)).ToList();

            var manageable = candidates.Where(x => x.CanManage).ToList();
            if (manageable.Count == 1)
            {
                draft.TargetId = manageable[0].Id;
                draft.TargetName = manageable[0].Name;
                return;
            }

            if (manageable.Count > 1)
            {
                warnings.Add($"Tìm thấy {manageable.Count} mục khớp \"{draft.TargetName}\". Vui lòng chọn chính xác trong bản nháp.");
                return;
            }

            if (candidates.Count > 0)
            {
                warnings.Add($"Bạn không có quyền quản lý/chia sẻ \"{candidates[0].Name}\".");
                return;
            }

            warnings.Add($"Không tìm thấy {(targetType == "wallet" ? "ví" : "ghi chú")} nào khớp \"{draft.TargetName}\". Vui lòng chọn từ danh sách.");
            return;
        }

        // Otherwise check CurrentPath (/notes/{guid} or /wallets/{guid})
        if (!string.IsNullOrWhiteSpace(currentPath))
        {
            var prefix = targetType == "wallet" ? "/wallets/" : "/notes/";
            if (currentPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var segment = currentPath[prefix.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (Guid.TryParse(segment, out var pathId))
                {
                    var match = items.FirstOrDefault(x => x.Id == pathId);
                    if (match is not null && match.CanManage)
                    {
                        draft.TargetId = match.Id;
                        draft.TargetName = match.Name;
                    }
                    else if (match is not null)
                    {
                        warnings.Add($"Bạn không có quyền chia sẻ \"{match.Name}\" đang mở.");
                    }
                }
            }
        }
    }

    public static List<VoiceDraftMissingField> BuildMissingFields(
        string intent,
        VoiceDraftPayload draft,
        List<string> warnings)
    {
        var list = new List<VoiceDraftMissingField>();

        switch (intent)
        {
            case "create_note":
                if (string.IsNullOrWhiteSpace(draft.NoteTitle))
                    list.Add(new("noteTitle", "Tiêu đề ghi chú", true, "Nhập tiêu đề cho ghi chú mới."));
                if (string.IsNullOrWhiteSpace(draft.NoteContent))
                    list.Add(new("noteContent", "Nội dung ghi chú", false, "Bạn chưa đọc nội dung; hãy bổ sung chi tiết trước khi bấm Tạo."));
                if (string.IsNullOrWhiteSpace(draft.NoteExpiresAt))
                    list.Add(new("noteExpiresAt", "Thời hạn ghi chú", false, "Tùy chọn: đặt ngày giờ hết hạn hoặc bật nhắc định kỳ."));
                if (string.IsNullOrWhiteSpace(draft.NoteColor))
                    list.Add(new("noteColor", "Màu nhãn ghi chú", false, "Tùy chọn: chọn màu thẻ để phân loại ghi chú."));
                break;

            case "create_wallet":
                if (string.IsNullOrWhiteSpace(draft.WalletName))
                    list.Add(new("walletName", "Tên ví", true, "Nhập tên ví (ví dụ: Ví chi tiêu, Quỹ nhóm)."));
                if (string.IsNullOrWhiteSpace(draft.WalletType))
                    list.Add(new("walletType", "Loại ví", true, "Chọn loại ví: Personal, Shared, Cash hoặc Bank."));
                if (string.IsNullOrWhiteSpace(draft.WalletCurrency))
                    list.Add(new("walletCurrency", "Tiền tệ", true, "Chọn đơn vị tiền tệ (ví dụ: VND, USD, EUR)."));
                if (!draft.WalletInitialBalance.HasValue)
                    list.Add(new("walletInitialBalance", "Số dư ban đầu", true, "Nhập số dư khởi tạo cho ví (hoặc 0 nếu bắt đầu từ 0)."));
                if (!draft.WalletMonthlyBudget.HasValue)
                    list.Add(new("walletMonthlyBudget", "Ngân sách tháng", false, "Tùy chọn: đặt hạn mức chi tiêu hàng tháng."));
                if (string.IsNullOrWhiteSpace(draft.WalletDescription))
                    list.Add(new("walletDescription", "Mô tả ví", false, "Tùy chọn: ghi chú mục đích sử dụng của ví."));
                break;

            case "share_note":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ghi chú cần chia sẻ", true, "Chọn ghi chú bạn sở hữu để mở form chia sẻ."));
                if (string.IsNullOrWhiteSpace(draft.ShareUsernameOrEmail))
                    list.Add(new("shareUsernameOrEmail", "Username hoặc Email", true, "Nhập username hoặc email người nhận."));
                if (!draft.NotePermission.HasValue)
                    list.Add(new("notePermission", "Quyền truy cập", true, "Chọn quyền: Viewer (1), Commenter (2) hoặc Editor (3)."));
                break;

            case "share_wallet":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ví cần chia sẻ", true, "Chọn ví bạn làm chủ để mở form chia sẻ."));
                if (string.IsNullOrWhiteSpace(draft.ShareUsernameOrEmail))
                    list.Add(new("shareUsernameOrEmail", "Username hoặc Email", true, "Nhập username hoặc email thành viên."));
                if (!draft.WalletRole.HasValue)
                    list.Add(new("walletRole", "Vai trò thành viên", true, "Chọn vai trò: Editor (2) hoặc Viewer (3)."));
                break;
        }

        return list;
    }

    private static string BuildSummary(string intent, VoiceDraftPayload draft) => intent switch
    {
        "create_note" => $"Bản nháp tạo ghi chú{(string.IsNullOrWhiteSpace(draft.NoteTitle) ? "" : $": \"{draft.NoteTitle}\"")}",
        "create_wallet" => $"Bản nháp tạo ví{(string.IsNullOrWhiteSpace(draft.WalletName) ? "" : $": \"{draft.WalletName}\"")}",
        "share_note" => $"Mở form chia sẻ ghi chú{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" \"{draft.TargetName}\"")}",
        "share_wallet" => $"Mở form chia sẻ ví{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" \"{draft.TargetName}\"")}",
        _ => "Chưa xác định được thao tác từ giọng nói"
    };

    private static string NormalizeSpokenEmail(string text)
    {
        var s = Regex.Replace(text, @"\s*(?:a\s*còng|a\s*móc|at)\s*", "@", RegexOptions.IgnoreCase);
        // Replace spoken "chấm" only inside email-like neighborhoods
        s = Regex.Replace(s, @"(?<=[A-Za-z0-9_@+-])\s+chấm\s+(?=[A-Za-z0-9-]+)", ".", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\s*@\s*", "@");
        return s;
    }

    private static decimal? ParseVietnameseAmount(string raw)
    {
        var s = raw.Trim().ToLowerInvariant();
        decimal multiplier = 1m;
        if (Regex.IsMatch(s, @"(tỷ|ty)\b")) multiplier = 1_000_000_000m;
        else if (Regex.IsMatch(s, @"(triệu|tr)\b")) multiplier = 1_000_000m;
        else if (Regex.IsMatch(s, @"(nghìn|ngàn|k)\b")) multiplier = 1_000m;

        var numToken = Regex.Match(s, @"[\d.,]+").Value;
        if (string.IsNullOrWhiteSpace(numToken))
            return null;

        // Treat single dot/comma with 3 trailing digits and multiplier == 1 as thousands separator
        if (multiplier == 1m && Regex.IsMatch(numToken, @"^\d{1,3}([.,]\d{3})+$"))
            numToken = numToken.Replace(".", string.Empty).Replace(",", string.Empty);
        else
            numToken = numToken.Replace(",", ".");

        return decimal.TryParse(numToken, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? parsed * multiplier
            : null;
    }

    private static string CleanPhrase(string value) =>
        value.Trim().Trim(',', '.', ';', ':', '"', '\'').Trim();

    private static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch == 'đ' ? 'd' : ch == 'Đ' ? 'D' : ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC).Trim();
    }
}
