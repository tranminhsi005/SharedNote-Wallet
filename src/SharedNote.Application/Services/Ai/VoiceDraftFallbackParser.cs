using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SharedNote.Application.DTOs.Ai;

namespace SharedNote.Application.Services.Ai;

/// <summary>Deterministic Vietnamese NLU fallback that never guesses unspoken fields.</summary>
public static class VoiceDraftFallbackParser
{
    public const string UnsupportedActionMessage = "Tôi không thể thực hiện công việc này.";

    private static readonly Regex LeadingPolitePrefixRegex = new(
        @"^(?:(?:(?:agent|trợ\s*lý)(?:\s*ơi)?[,:\s]+)?(?:hãy|làm\s*ơn|vui\s*lòng|tôi\s*muốn|mình\s*muốn|muốn|cần|nhờ|giúp\s*(?:tôi|mình|em|anh|chị)|hộ\s*(?:tôi|mình|em|anh|chị)|cho\s*(?:tôi|mình|em|anh|chị)|điền(?:\s*sẵn)?(?:\s*bản\s*(?:nháp|giáp|nhác|nhát))?|bản\s*(?:nháp|giáp|nhác|nhát))\s+)+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex LeadingDeleteRegex = new(
        @"^(xóa\s*bỏ|xoá\s*bỏ|xóa|xoá|gỡ\s*bỏ|gỡ|hủy\s*chia\s*sẻ|huỷ\s*chia\s*sẻ|thu\s*hồi|dọn\s*thùng\s*rác|delete|remove)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CreateOrEditLeadInRegex = new(
        @"^(tạo|thêm|viết|lưu|sửa|chỉnh\s*sửa|cập\s*nhật|bình\s*luận|comment|chuyển\s*tiền|chuyển\s*khoản)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ExplicitDeleteTargetRegex = new(
        @"\b(xóa\s*bỏ|xoá\s*bỏ|xóa|xoá|gỡ\s*bỏ|hủy\s*chia\s*sẻ|huỷ\s*chia\s*sẻ|thu\s*hồi|delete|remove)\s+(?:giúp\s+(?:tôi|mình)\s+|hộ\s+(?:tôi|mình)\s+|hết\s+|toàn\s*bộ\s+|tất\s*cả\s+|cái\s+|các\s+)?(?:ghi\s*chú|note|ví|quỹ|wallet|công\s*việc|todo|giao\s*dịch|bình\s*luận|comment|thành\s*viên|quyền\s*chia\s*sẻ|chia\s*sẻ|thùng\s*rác|tài\s*khoản)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SharePhraseRegex = new(
        @"(chia sẻ|share|mời|thêm thành viên)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex UpdateVerbRegex = new(
        @"^(?:hãy\s+|làm\s*ơn\s+|giúp\s+(?:tôi|mình)\s+)?(sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TransferPhraseRegex = new(
        @"(chuyển\s*tiền|chuyển\s*khoản)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TransactionAmountRegex = new(
        @"(?:(?:có\s+)?(?:số\s*tiền|giá|hết|khoảng|tốn)(?:\s*(?:là|:))?\s*)?(?<![\dA-Za-zÀ-ỹ/.-])(?<num>(?:\d{1,3}(?:[.,]\d{3})+|\d+(?:[.,]\d+)?)\s*(?:tỷ|ty|triệu|tr|nghìn|ngàn|k|đồng|vnđ|vnd|usd|đ|\$)(?=$|[\s,.;:!?)])|(?:\d{1,3}(?:[.,]\d{3})+|\d{3,})(?=$|[\s,.;:!?)]))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CommentPhraseRegex = new(
        @"(bình\s*luận|comment|nhận\s*xét)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ProfilePhraseRegex = new(
        @"(hồ\s*sơ|thông\s*tin\s*cá\s*nhân|profile|đổi\s*tên\s*của\s*tôi|cập\s*nhật\s*địa\s*chỉ|ngày\s*sinh)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TodoWordRegex = new(
        @"\b(công\s*việc|todo|việc\s*cần\s*làm|nhiệm\s*vụ|đầu\s*việc)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TxPhraseRegex = new(
        @"(giao\s*dịch|khoản\s*thu|khoản\s*chi|thu\s*nhập|chi\s*tiêu|chi\s*phí|^\s*(?:chi|thu)\s+[\d.,]+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WalletWordRegex = new(
        @"\b(ví|quỹ|wallet)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NoteWordRegex = new(
        @"\b(ghi\s*chú|note)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CreateWalletRegex = new(
        @"(?:tạo|thêm)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(ví|quỹ|wallet)\b|mở\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(ví|quỹ|wallet)\s+mới\b|mở\s+(?:một|1)\s+(ví|quỹ|wallet)\b|\bví\s+mới\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FindTransactionRegex = new(
        @"(?:^(?:(?:agent|trợ\s*lý)(?:\s*ơi)?[,:\s]+)?(?:hãy|làm\s*ơn|vui\s*lòng|tôi\s*muốn|mình\s*muốn|giúp\s*(?:tôi|mình)|cho\s*(?:tôi|mình)(?:\s+xem)?)\s+)*(?:tìm(?:\s*kiếm)?|xem|kiểm\s*tra|lọc|hiển\s*thị|mở)\s+.*?\b(?:giao\s*dịch|khoản\s*thu|khoản\s*chi)\b|\b(?:giao\s*dịch|khoản\s*thu|khoản\s*chi)\s+.*?\b(?:gần\s*đây\s*nhất|gần\s*nhất|mới\s*nhất|vừa\s*rồi|vừa\s*tạo|cuối\s*cùng)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex OpenVerbPrefixRegex = new(
        @"^(?:(?:(?:agent|trợ\s*lý)(?:\s*ơi)?[,:\s]+)?(?:hãy|làm\s*ơn|vui\s*lòng|tôi\s*muốn|mình\s*muốn|em\s*muốn|muốn|cần|giúp\s*(?:tôi|mình)|cho\s*(?:tôi|mình)(?:\s+xem)?)\s+)*(?:mở|vào|vô|đi\s*(?:tới|đến|sang|vào|về)|di\s*chuyển\s*(?:tới|đến|sang|vào|về)?|chuyển\s*(?:sang|tới|đến|về)|quay\s*(?:về|lại)|trở\s*(?:về|lại)|về|qua|dẫn\s*(?:(?:tôi|mình|em|anh|chị)\s+)?(?:tới|đến|sang|vào|về)|đưa\s*(?:(?:tôi|mình|em|anh|chị)\s+)?(?:tới|đến|sang|vào|về)|tìm(?:\s*kiếm)?|xem|hiển\s*thị|truy\s*cập|kiểm\s*tra)\s+(?:(?:chi\s*tiết|thông\s*tin|nội\s*dung|trang|mục|phần|cái)\s+)*(?:của\s+)?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NavigatePageRegex = new(
        @"^(?:(?:(?:agent|trợ\s*lý)(?:\s*ơi)?[,:\s]+)?(?:hãy|làm\s*ơn|vui\s*lòng|tôi\s*muốn|mình\s*muốn|em\s*muốn|muốn|cần|giúp\s*(?:tôi|mình)|cho\s*(?:tôi|mình)(?:\s+xem)?)\s+)*(?:mở|vào|vô|đi\s*(?:tới|đến|sang|vào|về)|di\s*chuyển\s*(?:tới|đến|sang|vào|về)?|chuyển\s*(?:sang|tới|đến|về)|quay\s*(?:về|lại)|trở\s*(?:về|lại)|về|qua|dẫn\s*(?:(?:tôi|mình)\s+)?(?:tới|đến|sang|vào|về)|đưa\s*(?:(?:tôi|mình)\s+)?(?:tới|đến|sang|vào|về)|xem)\s+(?:(?:trang|mục|danh\s*sách|phần)\s+)?(?:tổng\s*quan|trang\s*chủ|dashboard|bảng\s*điều\s*khiển|thùng\s*rác|trash|thông\s*báo|notifications?|hồ\s*sơ|trang\s*cá\s*nhân|profile|tài\s*khoản)(?:\s+của\s+(?:tôi|mình))?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NavigateNamedSectionRegex = new(
        @"^(?:(?:(?:agent|trợ\s*lý)(?:\s*ơi)?[,:\s]+)?(?:hãy|làm\s*ơn|vui\s*lòng|tôi\s*muốn|mình\s*muốn|em\s*muốn|muốn|cần|giúp\s*(?:tôi|mình)|cho\s*(?:tôi|mình)(?:\s+xem)?)\s+)*(?:mở|vào|vô|đi\s*(?:tới|đến|sang|vào|về)|di\s*chuyển\s*(?:tới|đến|sang|vào|về)?|chuyển\s*(?:sang|tới|đến|về)|quay\s*(?:về|lại)|trở\s*(?:về|lại)|về|qua|dẫn\s*(?:(?:tôi|mình)\s+)?(?:tới|đến|sang|vào|về)|đưa\s*(?:(?:tôi|mình)\s+)?(?:tới|đến|sang|vào|về)|xem)\s+(?:(?:trang|mục|danh\s*sách|phần)\s+(?:ví|ví\s*cá\s*nhân|tất\s*cả\s*(?:các\s+)?ví|các\s+ví|trí|wallet|ghi\s*chú|khi\s*chú|note|(?:lịch\s*)?công\s*việc|todo|thông\s*báo|thùng\s*rác|hồ\s*sơ|tổng\s*quan|trang\s*chủ|dashboard)|(?:tất\s*cả\s+)?(?:các\s+)?(?:ví|quỹ|wallet)(?:\s*cá\s*nhân)?|(?:tất\s*cả\s+)?(?:các\s+)?(?:ghi\s*chú|note)|(?:lịch\s*công\s*việc|(?:tất\s*cả\s+)?(?:các\s+)?(?:công\s*việc|todo)))(?:\s+của\s+(?:tôi|mình))?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NavigateWalletSettingsRegex = new(
        @"^(?:(?:(?:agent|trợ\s*lý)(?:\s*ơi)?[,:\s]+)?(?:hãy|làm\s*ơn|vui\s*lòng|tôi\s*muốn|mình\s*muốn|em\s*muốn|muốn|cần|giúp\s*(?:tôi|mình))\s+)*(?:mở|vào|vô|xem|đi\s*(?:tới|đến)|di\s*chuyển\s*(?:tới|đến)?)\s+(?:cài\s*đặt|quản\s*lý|thành\s*viên)\s+(?:ví|quỹ|wallet)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CreateNoteRegex = new(
        @"(?:tạo|thêm|viết|lưu|soạn|điền(?:\s*sẵn)?(?:\s*bản\s*(?:nháp|giáp|nhác|nhát))?)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(?:ghi\s*chú|note)\b|\b(?:ghi\s*chú|note)\s+mới\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex QuestionSentenceRegex = new(
        @"\b(có\s+(?:các|những|mấy|bao\s*nhiêu)|(?:ghi\s*chú|note|ví|quỹ|quý|wallet|công\s*việc|todo|giao\s*dịch|thông\s*báo)\s+nào|bao\s*nhiêu|mấy\s+(?:ghi\s*chú|ví|công\s*việc|giao\s*dịch)|gồm\s*(?:những|các)|là\s*gì|đang\s*có\s*(?:những|các|gì))\b|\?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RestoreNoteRegex = new(
        @"\b(khôi\s*phục|phục\s*hồi|lấy\s*lại|restore)\s+(?:lại\s+)?(?:(?:cái|các)\s+)?(?:ghi\s*chú|note)\b|\b(?:mở|vào)\s+thùng\s*rác\b.*?\b(?:khôi\s*phục|phục\s*hồi|lấy\s*lại|restore)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex PinNoteRegex = new(
        @"\b(bỏ\s*ghim|hủy\s*ghim|huỷ\s*ghim|gỡ\s*ghim|unpin|ghim|pin|game)\s+(?:lại\s+)?(?:(?:cái|một|1)\s+)?(?:ghi\s*chú|khi\s*chú|note)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ToggleTodoLeadRegex = new(
        @"^(?:bỏ\s*(?:đánh\s*dấu|hoàn\s*thành|tích)|đánh\s*dấu|tích(?:\s*chọn)?|hoàn\s*thành\s+(?:các\s+)?(?:công\s*việc|việc|todo|nhiệm\s*vụ))\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WalletReportRegex = new(
        @"\b(báo\s*cáo\s*(?:tổng\s*quan|thu\s*chi|theo\s*tháng|theo\s*tuần|theo\s*năm|giao\s*dịch|ví|ghi\s*chú|note|công\s*việc|todo)|thống\s*kê\s*(?:tổng\s*quan|thu\s*chi|giao\s*dịch|ví|ghi\s*chú|công\s*việc|todo)|xuất\s*(?:file\s*)?(?:csv|biểu\s*đồ)(?:\s*báo\s*cáo)?)\b|(?:^|[\s,.;:!?])(?:xem|mở|vào|đi\s*tới|chuyển\s*(?:sang|tới|đến)|hiển\s*thị|lọc|tổng\s*hợp|tóm\s*tắt|tạo|lập)\s+(?:(?:phần|mục|trang)\s+)?báo\s*cáo\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WalletSettingsViewRegex = new(
        @"(?:xem|mở|vào|đi\s*tới|hiển\s*thị|kiểm\s*tra)\s+(?:(?:danh\s*sách|lịch\s*sử|nhật\s*ký)\s+)?(?:thành\s*viên|chuyển\s*tiền|hoạt\s*động|cài\s*đặt|quản\s*lý|audit\s*log)\s+(?:(?:của|trong|ở)\s+)?(?:ví|quỹ|wallet)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CompoundActionClauseRegex = new(
        @"\b(?:và|rồi|để)\s+(?:tạo|thêm|viết|lưu|ghi|sửa|chỉnh\s*sửa|cập\s*nhật|chia\s*sẻ|bình\s*luận|comment|chuyển\s*tiền|chuyển\s*khoản|chi|thu)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex EmailRegex = new(
        @"[\w.+-]+@[\w-]+(?:\.[\w-]+)+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TodoOrdinalMarkerRegex = new(
        @"(?:(?:công\s*việc|todo|đầu\s*việc|nhiệm\s*vụ|việc|vậy|mục|bước)\s+)?(?:thứ\s+(?:nhất|hai|ba|tư|bốn|năm|sáu|bảy|tám|chín|mười|\d+)|số\s+\d+|\b\d+[.)])\s*(?:(?:là\b|:|-)\s*)?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex IsoDateRegex = new(
        @"\b(?<y>\d{4})-(?<m>\d{1,2})-(?<d>\d{1,2})\b",
        RegexOptions.Compiled);

    private static readonly Regex SpokenDateRegex = new(
        @"(?:ngày\s*)?(?<d>\d{1,2})\s+tháng\s+(?<m>\d{1,2})\s+năm\s+(?<y>\d{4})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NumericDateRegex = new(
        @"(?<d>\d{1,2})\s*[/-]\s*(?<m>\d{1,2})\s*[/-]\s*(?<y>\d{4})",
        RegexOptions.Compiled);

    private static readonly (Regex Regex, string Hex)[] NoteColorPatterns =
    [
        (new Regex(@"(?:,?\s*(?:với\s+)?màu\s+(?:xanh\s*chuối|lime))", RegexOptions.IgnoreCase | RegexOptions.Compiled), "#C6FF3D"),
        (new Regex(@"(?:,?\s*(?:với\s+)?màu\s+(?:xanh\s*lá|lục))", RegexOptions.IgnoreCase | RegexOptions.Compiled), "#34D399"),
        (new Regex(@"(?:,?\s*(?:với\s+)?màu\s+(?:xanh\s*dương|xanh\s*biển|xanh))", RegexOptions.IgnoreCase | RegexOptions.Compiled), "#38BDF8"),
        (new Regex(@"(?:,?\s*(?:với\s+)?màu\s+đỏ)", RegexOptions.IgnoreCase | RegexOptions.Compiled), "#F87171"),
        (new Regex(@"(?:,?\s*(?:với\s+)?màu\s+vàng)", RegexOptions.IgnoreCase | RegexOptions.Compiled), "#FBBF24"),
        (new Regex(@"(?:,?\s*(?:với\s+)?màu\s+tím)", RegexOptions.IgnoreCase | RegexOptions.Compiled), "#A78BFA"),
    ];

    private static readonly (Regex Regex, int Value)[] TodoPriorityPatterns =
    [
        (new Regex(@"(?:,?\s*(?:với\s+)?)?(?:mức\s*độ\s*ưu\s*tiên|độ\s*ưu\s*tiên|mức\s*độ|ưu\s*tiên|mức)\s*(?:(?:là|thành|sang|:)\s*)?(khẩn\s*cấp|rất\s*cao|urgent)", RegexOptions.IgnoreCase | RegexOptions.Compiled), 4),
        (new Regex(@"(?:,?\s*(?:với\s+)?)?(?:mức\s*độ\s*ưu\s*tiên|độ\s*ưu\s*tiên|mức\s*độ|ưu\s*tiên|mức)\s*(?:(?:là|thành|sang|:)\s*)?(cao|high)", RegexOptions.IgnoreCase | RegexOptions.Compiled), 3),
        (new Regex(@"(?:,?\s*(?:với\s+)?)?(?:mức\s*độ\s*ưu\s*tiên|độ\s*ưu\s*tiên|mức\s*độ|ưu\s*tiên|mức)\s*(?:(?:là|thành|sang|:)\s*)?(trung\s*bình|vừa|medium)", RegexOptions.IgnoreCase | RegexOptions.Compiled), 2),
        (new Regex(@"(?:,?\s*(?:với\s+)?)?(?:mức\s*độ\s*ưu\s*tiên|độ\s*ưu\s*tiên|mức\s*độ|ưu\s*tiên|mức)\s*(?:(?:là|thành|sang|:)\s*)?(thấp|low)", RegexOptions.IgnoreCase | RegexOptions.Compiled), 1),
    ];

    private static readonly (string[] Keywords, string Path, string TargetName)[] StaticNavRoutes =
    [
        (["thung rac", "trash"], "/notes/trash", "Thùng rác"),
        (["thong bao", "notification"], "/notifications", "Thông báo"),
        (["ho so", "trang ca nhan", "profile", "tai khoan"], "/profile", "Hồ sơ cá nhân"),
        (["lich cong viec", "cong viec", "todo"], "/todos", "Công việc"),
        (["ghi chu", "khi chu", "note"], "/notes", "Ghi chú"),
    ];

    private static readonly Regex FilterTodosCueRegex = new(
        @"\b(lọc|filter|sắp\s*xếp|xóa\s*bộ\s*lọc|bỏ\s*lọc)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex StandalonePriorityRegex = new(
        @"^(?:(?:mức\s*độ\s*ưu\s*tiên|độ\s*ưu\s*tiên|mức\s*độ|ưu\s*tiên|mức)\s*(?:là|:)?\s*)?(?<lvl>khẩn\s*cấp|rất\s*cao|urgent|cao|high|trung\s*bình|vừa|medium|thấp|low)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex PerItemPriorityOverrideRegex = new(
        @"(?:,?\s*|\s+)(?:riêng|còn)\s+(?<target>.+?)\s+(?:với\s+)?(?:mức\s*độ\s*ưu\s*tiên|độ\s*ưu\s*tiên|mức\s*độ|ưu\s*tiên|mức)\s*(?:(?:là|thành|sang|:)\s*)?(?<lvl>khẩn\s*cấp|rất\s*cao|urgent|cao|high|trung\s*bình|vừa|medium|thấp|low)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ClockTimeRegex = new(
        @"(?:(?:hết\s*hạn|thời\s*hạn|hạn|deadline)\s*(?:là|:)?\s*)?(?:(?:vào|từ)\s+)?(?:lúc\s+)?(?:(?<periodBefore>sáng|trưa|chiều|tối|đêm)\s+)?(?<h>\d{1,2})\s*(?:(?<sep>:|h|g|giờ)\s*(?<m>\d{1,2}|rưỡi)?)\s*(?<periodAfter>sáng|trưa|chiều|tối|đêm|am|pm)?(?=$|[\s,.;:!?)])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RelativeDateRegex = new(
        @"(?:(?:vào|trong)\s+)?(?:ngày\s+)?(?<rel>hôm\s*nay|ngày\s*mai|mai|hôm\s*sau|ngày\s*mốt|mốt|ngày\s*kia|(?<=sáng\s|trưa\s|chiều\s|tối\s|đêm\s)nay)(?=$|[\s,.;:!?)])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex DayMonthYearSpokenRegex = new(
        @"(?:(?:vào|trong)\s+)?(?:ngày\s*)?(?<d>\d{1,2})\s+tháng\s+(?<m>\d{1,2})(?:\s+năm\s+(?<y>\d{4}))?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex DayMonthNumericRegex = new(
        @"(?:(?:vào|trong)\s+)?(?:ngày\s+)?(?<d>\d{1,2})\s*[/-]\s*(?<m>\d{1,2})(?:\s*[/-]\s*(?<y>\d{4}))?(?=$|[\s,.;:!?)])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HashSet<string> SplitStopwords = new(StringComparer.OrdinalIgnoreCase)
    {
        "cua", "và", "va", "cho", "voi", "là", "la", "de", "các", "cac", "nhung", "một", "mot", "này", "nay", "đến", "den", "từ", "tu", "vào", "vao", "trong", "sau"
    };

    public static VoiceDraftResponse Parse(VoiceDraftRequest request)
    {
        var transcript = (request.Transcript ?? string.Empty).Trim();
        var warnings = new List<string>();
        var draft = new VoiceDraftPayload();

        var intent = DetectIntent(transcript, request.CurrentPath);

        switch (intent)
        {
            case "create_note":
                ExtractCreateNote(transcript, draft, request.ClientNowIso);
                break;
            case "update_note":
                draft.TargetType = "note";
                ExtractUpdateNote(transcript, draft, request, warnings);
                break;
            case "share_note":
                draft.TargetType = "note";
                ExtractShare(transcript, isWallet: false, draft, request, warnings);
                break;
            case "add_comment":
                draft.TargetType = "note";
                ExtractAddComment(transcript, draft, request, warnings);
                break;
            case "update_comment":
                draft.TargetType = "note";
                ExtractUpdateComment(transcript, draft, request, warnings);
                break;
            case "create_todo":
                draft.TargetType = "note";
                ExtractCreateTodo(transcript, draft, request, warnings);
                break;
            case "update_todo":
                draft.TargetType = "note";
                ExtractUpdateTodo(transcript, draft, request, warnings);
                break;
            case "filter_todos":
                ExtractFilterTodos(transcript, draft, request, warnings);
                break;
            case "create_wallet":
                ExtractCreateWallet(transcript, draft);
                break;
            case "update_wallet":
                draft.TargetType = "wallet";
                ExtractUpdateWallet(transcript, draft, request, warnings);
                break;
            case "share_wallet":
                draft.TargetType = "wallet";
                ExtractShare(transcript, isWallet: true, draft, request, warnings);
                break;
            case "create_transaction":
                draft.TargetType = "wallet";
                ExtractCreateTransaction(transcript, draft, request, warnings);
                break;
            case "update_transaction":
                draft.TargetType = "wallet";
                ExtractUpdateTransaction(transcript, draft, request, warnings);
                break;
            case "create_transfer":
                draft.TargetType = "wallet";
                ExtractCreateTransfer(transcript, draft, request, warnings);
                break;
            case "update_profile":
                ExtractUpdateProfile(transcript, draft);
                break;
            case "navigate":
                ExtractNavigate(transcript, draft, request, warnings);
                break;
            case "open_wallet":
                draft.TargetType = "wallet";
                ExtractOpenWallet(transcript, draft, request, warnings);
                break;
            case "open_note":
                draft.TargetType = "note";
                ExtractOpenNote(transcript, draft, request, warnings);
                break;
            case "open_todo":
                draft.TargetType = "note";
                ExtractOpenTodo(transcript, draft, request, warnings);
                break;
            case "find_transaction":
                draft.TargetType = "wallet";
                ExtractFindTransaction(transcript, draft, request, warnings);
                break;
            case "restore_note":
                draft.TargetType = "note";
                ExtractRestoreNote(transcript, draft, request, warnings);
                break;
            case "pin_note":
                draft.TargetType = "note";
                ExtractPinNote(transcript, draft, request, warnings);
                break;
            case "toggle_todo":
                ExtractToggleTodo(transcript, draft, request);
                break;
            case "view_wallet_report":
                draft.TargetType = "wallet";
                ExtractWalletReport(transcript, draft, request, warnings);
                break;
            case "unsupported":
                break;
            default:
                if (TryInferOpenEntityIntent(transcript, request, draft, warnings, out var inferredIntent))
                {
                    intent = inferredIntent;
                    break;
                }
                warnings.Add(
                    "Chưa nhận diện rõ thao tác. Hãy thử nói: Tạo/Sửa ghi chú, Thêm/Sửa công việc, Bình luận, Tạo/Sửa ví, Ghi thu/chi, Chuyển tiền, Chia sẻ hoặc Cập nhật hồ sơ.");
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

    public static bool IsDeleteRequest(string? transcript)
    {
        var trimmed = (transcript ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return false;

        var stripped = LeadingPolitePrefixRegex.Replace(trimmed, string.Empty).Trim();
        if (Regex.IsMatch(stripped, @"^(?:xóa|xoá)\s+bộ\s+lọc\b", RegexOptions.IgnoreCase) &&
            !ExplicitDeleteTargetRegex.IsMatch(trimmed))
        {
            return false;
        }

        if (LeadingDeleteRegex.IsMatch(stripped))
            return true;

        if (!CreateOrEditLeadInRegex.IsMatch(stripped) && ExplicitDeleteTargetRegex.IsMatch(trimmed))
            return true;

        return false;
    }

    public static bool HasProfileUpdateCue(string? text, string? currentPath = null)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var hasField = Regex.IsMatch(
            text,
            @"\b(địa\s*chỉ|họ\s*(?:và\s*)?tên|tên\s*đầy\s*đủ|ngày\s*(?:tháng\s*năm\s*)?sinh|năm\s*sinh)\b",
            RegexOptions.IgnoreCase);
        var hasUpdateVerb = Regex.IsMatch(
            text,
            @"\b(cập\s*nhật|sửa|chỉnh\s*sửa|chỉnh|đổi|thay\s*đổi|thay|điền|nhập|ghi|đặt|bản\s*(?:nháp|giáp|nhác|nhát))\b",
            RegexOptions.IgnoreCase);
        var isOnProfilePage = string.Equals(currentPath?.Trim(), "/profile", StringComparison.OrdinalIgnoreCase);

        return (hasField && (hasUpdateVerb || isOnProfilePage || ProfilePhraseRegex.IsMatch(text))) ||
               (hasUpdateVerb && ProfilePhraseRegex.IsMatch(text));
    }

    public static bool IsPinNoteRequest(string? transcript) =>
        !string.IsNullOrWhiteSpace(transcript) && PinNoteRegex.IsMatch(transcript);

    public static string DetectIntent(string transcript, string? currentPath)
    {
        if (IsPinNoteRequest(transcript))
            return "pin_note";

        if (IsDeleteRequest(transcript))
            return "unsupported";

        if (RestoreNoteRegex.IsMatch(transcript))
            return "restore_note";

        var stripped = LeadingPolitePrefixRegex.Replace(transcript.Trim(), string.Empty).Trim();
        if (!QuestionSentenceRegex.IsMatch(transcript) && ToggleTodoLeadRegex.IsMatch(stripped))
            return "toggle_todo";
        var isUpdate = UpdateVerbRegex.IsMatch(transcript) ||
                       Regex.IsMatch(
                           transcript,
                           @"\b(sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:(?:tiêu\s*đề|tên|nội\s*dung|mô\s*tả|loại|tiền\s*tệ|mức\s*độ(?:\s*ưu\s*tiên)?|độ\s*ưu\s*tiên|ưu\s*tiên|hạn(?:\s*hoàn\s*thành)?)\s+(?:của\s+)?)?(?:ghi\s*chú|note|ví|quỹ|wallet|công\s*việc|todo|giao\s*dịch|bình\s*luận|comment|nhận\s*xét|hồ\s*sơ)",
                           RegexOptions.IgnoreCase);
        var hasShare = SharePhraseRegex.IsMatch(transcript);
        var hasWalletWord = WalletWordRegex.IsMatch(transcript);
        var hasNoteWord = NoteWordRegex.IsMatch(transcript);

        if (HasProfileUpdateCue(transcript, currentPath))
            return "update_profile";

        var isFilterTodos =
            !CreateOrEditLeadInRegex.IsMatch(stripped) &&
            !WalletReportRegex.IsMatch(transcript) &&
            !QuestionSentenceRegex.IsMatch(transcript) &&
            ((FilterTodosCueRegex.IsMatch(stripped) &&
              (TodoWordRegex.IsMatch(transcript) ||
               Regex.IsMatch(transcript, @"\b(lịch\s*công\s*việc|trạng\s*thái|mức\s*độ|ưu\s*tiên)\b", RegexOptions.IgnoreCase) ||
               string.Equals(currentPath?.Trim(), "/todos", StringComparison.OrdinalIgnoreCase))) ||
             Regex.IsMatch(
                 stripped,
                 @"^(?:xem|tìm(?:\s*kiếm)?|hiển\s*thị|mở)\s+(?:(?:danh\s*sách|các|những|trang|mục)\s+)*(?:lịch\s*công\s*việc|công\s*việc|todo)\s+.*?\b(?:đã\s*hoàn\s*thành|đã\s*xong|chưa\s*hoàn\s*thành|chưa\s*xong|đang\s*làm|quá\s*hạn|trễ\s*hạn|trạng\s*thái|ưu\s*tiên|mức\s*độ|khẩn\s*cấp|sắp\s*xếp|tăng\s*dần|giảm\s*dần)\b",
                 RegexOptions.IgnoreCase));

        if (isFilterTodos)
            return "filter_todos";

        if (!Regex.IsMatch(stripped, @"^(?:tạo|thêm|viết|lưu|sửa|cập\s*nhật)\s+(?:ghi\s*chú|note|công\s*việc|todo|giao\s*dịch|ví|quỹ|wallet)\b", RegexOptions.IgnoreCase) &&
            WalletReportRegex.IsMatch(transcript))
            return "view_wallet_report";

        if (WalletSettingsViewRegex.IsMatch(transcript) || NavigateWalletSettingsRegex.IsMatch(transcript))
            return "navigate";

        if (!CompoundActionClauseRegex.IsMatch(transcript) && FindTransactionRegex.IsMatch(transcript))
            return "find_transaction";

        if (NavigatePageRegex.IsMatch(transcript) ||
            NavigateNamedSectionRegex.IsMatch(transcript))
        {
            return "navigate";
        }

        if (!CreateOrEditLeadInRegex.IsMatch(stripped) &&
            !CompoundActionClauseRegex.IsMatch(transcript) &&
            OpenVerbPrefixRegex.IsMatch(transcript))
        {
            var afterOpen = OpenVerbPrefixRegex.Replace(transcript.Trim(), string.Empty).Trim();
            if (Regex.IsMatch(afterOpen, @"^(?:công\s*việc|todo|việc\s*cần\s*làm|nhiệm\s*vụ)\s+\S+", RegexOptions.IgnoreCase))
                return "open_todo";
            if (!CreateWalletRegex.IsMatch(transcript) &&
                Regex.IsMatch(afterOpen, @"^(?:ví|quỹ|quý|phí|wallet)\s+(?!của\s+(?:tôi|mình)\s*$)(?!cá\s*nhân\s*$)\S+", RegexOptions.IgnoreCase))
                return "open_wallet";
            if (!Regex.IsMatch(stripped, @"^(?:tạo|thêm|viết|lưu)\b", RegexOptions.IgnoreCase) &&
                !Regex.IsMatch(afterOpen, @"^(?:ghi\s*chú|khi\s*chú|note)\s+mới\b", RegexOptions.IgnoreCase) &&
                Regex.IsMatch(afterOpen, @"^(?:ghi\s*chú|khi\s*chú|note)\s+(?!của\s+(?:tôi|mình)\s*$)\S+", RegexOptions.IgnoreCase))
                return "open_note";
        }

        if (ProfilePhraseRegex.IsMatch(transcript))
            return "update_profile";

        if (TransferPhraseRegex.IsMatch(transcript))
            return "create_transfer";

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

        if (CommentPhraseRegex.IsMatch(transcript))
            return isUpdate ? "update_comment" : "add_comment";

        if (TxPhraseRegex.IsMatch(transcript))
            return isUpdate ? "update_transaction" : "create_transaction";

        if (!QuestionSentenceRegex.IsMatch(transcript) && TodoWordRegex.IsMatch(transcript))
            return isUpdate ? "update_todo" : "create_todo";

        if (isUpdate && hasWalletWord)
            return "update_wallet";

        if (isUpdate && hasNoteWord)
            return "update_note";

        if (CreateWalletRegex.IsMatch(transcript))
            return "create_wallet";

        if (!QuestionSentenceRegex.IsMatch(transcript) && CreateNoteRegex.IsMatch(transcript))
            return "create_note";

        return "unknown";
    }

    private static void ExtractCreateNote(string text, VoiceDraftPayload draft, string? clientNowIso = null)
    {
        var stripped = LeadingPolitePrefixRegex.Replace(text.Trim(), string.Empty).Trim();
        var body = Regex.Replace(
            stripped,
            @"^(?:tạo|thêm|viết|lưu|soạn)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(?:ghi\s*chú|note)(?:\s+mới)?\s*",
            string.Empty,
            RegexOptions.IgnoreCase).Trim();
        body = StripLeadingFieldFiller(body);

        ExtractNoteColorAndRecurring(ref body, draft);

        if (string.IsNullOrWhiteSpace(draft.NoteExpiresAt) &&
            TryExtractVietnameseDateTime(ref body, clientNowIso, out var extractedIso))
        {
            draft.NoteExpiresAt = extractedIso;
        }

        var splitMatch = Regex.Match(
            body,
            @"(?:^|\s)(?:tiêu\s*đề\s*(?:là|:)?\s*)?(?<title>.+?)\s*(?:,?\s*(?:với\s+)?(?:nội\s*dung|chi\s*tiết)\s*(?:là|:)?\s*(?<content>.+))$",
            RegexOptions.IgnoreCase);

        if (splitMatch.Success)
        {
            draft.NoteTitle = StripLeadingFieldFiller(CleanPhrase(splitMatch.Groups["title"].Value));
            draft.NoteContent = StripLeadingFieldFiller(CleanPhrase(splitMatch.Groups["content"].Value));
        }
        else
        {
            var titleOnly = Regex.Replace(body, @"^(?:có\s+)?(?:tiêu\s*đề|tên)(?:\s*(?:là|:))?\s*", string.Empty, RegexOptions.IgnoreCase);
            titleOnly = StripLeadingFieldFiller(CleanPhrase(titleOnly));
            if (!string.IsNullOrWhiteSpace(titleOnly))
                draft.NoteTitle = titleOnly;
        }
    }

    public static void ExtractUpdateNote(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var body = text;
        ExtractNoteColorAndRecurring(ref body, draft);

        var targetMatch = Regex.Match(
            body,
            @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:(?:tiêu\s*đề|tên|nội\s*dung|chi\s*tiết)\s+(?:của\s+)?)?(?:ghi\s*chú|note)\s+(?<target>.+?)(?=\s*(?:,?\s*(?:và\s+)?(?:thành\b|là\b|tiêu\s*đề\b|nội\s*dung\b|chi\s*tiết\b)|$))",
            RegexOptions.IgnoreCase);

        if (targetMatch.Success && string.IsNullOrWhiteSpace(draft.TargetName))
        {
            var candidate = CleanPhrase(targetMatch.Groups["target"].Value);
            if (!string.IsNullOrWhiteSpace(candidate) &&
                !Regex.IsMatch(candidate, @"^(này|hiện\s*tại|đang\s*mở)$", RegexOptions.IgnoreCase))
            {
                draft.TargetName = candidate;
            }
        }

        if (string.IsNullOrWhiteSpace(draft.NoteTitle))
        {
            var directTitleMatch = Regex.Match(
                body,
                @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:(?:tiêu\s*đề|tên)\s+(?:của\s+)?)?(?:ghi\s*chú|note)\s+.+?\s+(?:thành|là)\s+(?<val>.+?)(?=\s*(?:,?\s*(?:và\s+)?(?:nội\s*dung|chi\s*tiết)|$))",
                RegexOptions.IgnoreCase);

            var titleMatch = directTitleMatch.Success
                ? directTitleMatch
                : Regex.Match(
                    body,
                    @"(?:tiêu\s*đề(?:\s*mới)?\s*(?:là|thành|:)|đổi\s+(?:tên|tiêu\s*đề)\s+thành)\s+(?<val>.+?)(?=\s*(?:,?\s*(?:và\s+)?(?:nội\s*dung|chi\s*tiết)|$))",
                    RegexOptions.IgnoreCase);

            if (titleMatch.Success &&
                !Regex.IsMatch(body, @"^(?:hãy\s+|làm\s*ơn\s+|giúp\s+(?:tôi|mình)\s+)?(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:nội\s*dung|chi\s*tiết)\s+", RegexOptions.IgnoreCase))
            {
                draft.NoteTitle = StripLeadingFieldFiller(CleanPhrase(titleMatch.Groups["val"].Value));
            }
        }

        if (string.IsNullOrWhiteSpace(draft.NoteContent))
        {
            var directContentMatch = Regex.Match(
                body,
                @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:nội\s*dung|chi\s*tiết)\s+(?:của\s+)?(?:ghi\s*chú|note)\s+.+?\s+(?:thành|là)\s+(?<val>.+?)(?=\s*(?:,?\s*(?:và\s+)?(?:tiêu\s*đề|tên)|$))",
                RegexOptions.IgnoreCase);

            var contentMatch = directContentMatch.Success
                ? directContentMatch
                : Regex.Match(
                    body,
                    @"(?:nội\s*dung(?:\s*mới)?|chi\s*tiết)\s*(?:là|thành|:)\s+(?<val>.+)$|(?<!(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+)(?:nội\s*dung(?:\s*mới)?|chi\s*tiết)\s+(?!của\s+(?:ghi\s*chú|note)\b)(?!ghi\s*chú\b)(?!note\b)(?<val>.+)$",
                    RegexOptions.IgnoreCase);

            if (contentMatch.Success)
                draft.NoteContent = StripLeadingFieldFiller(CleanPhrase(contentMatch.Groups["val"].Value));
        }

        ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false, preferBestMatch: true);
    }

    private static void ExtractAddComment(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var targetMatch = Regex.Match(
            text,
            @"(?:vào|trong|cho|trên)\s+(?:ghi\s*chú|note)\s+(?<target>.+?)(?=\s+(?:là|rằng|nội\s*dung|:|$))",
            RegexOptions.IgnoreCase);
        if (targetMatch.Success)
        {
            var spoken = CleanPhrase(targetMatch.Groups["target"].Value);
            if (!Regex.IsMatch(spoken, @"^(này|hiện\s*tại)$", RegexOptions.IgnoreCase))
                draft.TargetName = spoken;

            var tail = text[(targetMatch.Index + targetMatch.Length)..];
            var cleaned = StripLeadingFieldFiller(CleanPhrase(tail));
            if (!string.IsNullOrWhiteSpace(cleaned))
                draft.CommentContent = cleaned;
        }
        else
        {
            var contentMatch = Regex.Match(
                text,
                @"(?:bình\s*luận|comment|nhận\s*xét)(?:\s+(?:vào|cho)\s+(?:ghi\s*chú|note)\s+này)?(?:\s*(?:là|rằng|nội\s*dung|:))?\s+(?<content>.+)$",
                RegexOptions.IgnoreCase);
            if (contentMatch.Success)
            {
                var content = StripLeadingFieldFiller(CleanPhrase(contentMatch.Groups["content"].Value));
                if (!string.IsNullOrWhiteSpace(content))
                    draft.CommentContent = content;
            }
        }

        ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false);
    }

    public static void ExtractUpdateComment(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var body = text.Trim();

        var noteMatch = Regex.Match(
            body,
            @"\b(?:vào|trong|ở|của|trên)\s+(?:ghi\s*chú|note)\s+(?<target>.+?)(?=\s*(?:,?\s*(?:lại\s+thành|thành|sang|->|$)))",
            RegexOptions.IgnoreCase);
        if (noteMatch.Success)
        {
            var spokenNote = CleanPhrase(noteMatch.Groups["target"].Value);
            if (string.IsNullOrWhiteSpace(draft.TargetName) &&
                !Regex.IsMatch(spokenNote, @"^(này|hiện\s*tại)$", RegexOptions.IgnoreCase))
            {
                draft.TargetName = spokenNote;
            }
            body = (body[..noteMatch.Index] + " " + body[(noteMatch.Index + noteMatch.Length)..]).Trim();
        }

        var match = Regex.Match(
            body,
            @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:nội\s*dung\s+)?(?:của\s+)?(?:bình\s*luận|comment|nhận\s*xét)\s*(?:(?<old>.+?)\s+)?(?:lại\s+thành|thành|sang|->)\s+(?<new>.+)$",
            RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var oldText = CleanPhrase(match.Groups["old"].Value);
            if (!string.IsNullOrWhiteSpace(oldText) &&
                !Regex.IsMatch(oldText, @"^(này|của\s*tôi|vừa\s*rồi|mới\s*nhất)$", RegexOptions.IgnoreCase))
            {
                draft.SearchQuery = oldText;
            }

            var newText = StripLeadingFieldFiller(CleanPhrase(match.Groups["new"].Value));
            if (!string.IsNullOrWhiteSpace(newText))
                draft.CommentContent = newText;
        }

        ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false);

        if (request.Comments is { Count: > 0 } && !string.IsNullOrWhiteSpace(draft.SearchQuery))
        {
            var normQuery = NormalizeForMatch(draft.SearchQuery, stripEntityPrefix: false);
            var pool = draft.TargetId.HasValue
                ? request.Comments.OrderByDescending(c => c.NoteId == draft.TargetId.Value).ToList()
                : request.Comments;

            var hit = pool.FirstOrDefault(c => NormalizeForMatch(c.Content, stripEntityPrefix: false).Equals(normQuery, StringComparison.OrdinalIgnoreCase))
                      ?? pool.FirstOrDefault(c => NormalizeForMatch(c.Content, stripEntityPrefix: false).Contains(normQuery, StringComparison.OrdinalIgnoreCase));

            if (hit is not null)
            {
                draft.CommentId = hit.Id;
                if (!draft.TargetId.HasValue)
                {
                    draft.TargetId = hit.NoteId;
                    draft.TargetName = request.Notes?.FirstOrDefault(n => n.Id == hit.NoteId)?.Name;
                }
            }
        }
    }

    public static void ExtractCreateTodo(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var body = text;
        var priorityOverrides = ExtractPerItemPriorityOverrides(ref body);

        if (!draft.TodoPriority.HasValue)
            draft.TodoPriority = ExtractTodoPriority(ref body);

        var noteMatch = Regex.Match(
            body,
            @"\b(?:mở|vào|trong|cho|của)\s+(?:ghi\s*chú|note)\s+(?<target>.+?)(?=\s*(?:,?\s*(?:và\s+(?:tạo|thêm|viết|nhắc)|rồi\s+(?:tạo|thêm|viết|nhắc)|là\b|tên(?:\s*là)?\b|nội\s*dung(?:\s*là)?\b|với\s+(?:tên|nội\s*dung)\b|:|ưu\s*tiên|mức\s*độ|mức|hạn|$)))",
            RegexOptions.IgnoreCase);
        if (noteMatch.Success)
        {
            var spoken = CleanPhrase(noteMatch.Groups["target"].Value);
            if (string.IsNullOrWhiteSpace(draft.TargetName) &&
                !Regex.IsMatch(spoken, @"^(này|hiện\s*tại)$", RegexOptions.IgnoreCase))
            {
                draft.TargetName = spoken;
            }
            body = Regex.Replace(
                (body[..noteMatch.Index] + " " + body[(noteMatch.Index + noteMatch.Length)..]).Trim(),
                @"\s+",
                " ");
        }

        var isPluralCue = Regex.IsMatch(
            text,
            @"\b(các|những|nhiều|danh\s*sách|\d+)\s+(?:công\s*việc|todo|việc|nhiệm\s*vụ|đầu\s*việc)\b",
            RegexOptions.IgnoreCase);

        if (draft.TodoItems is null || draft.TodoItems.Count <= 1)
        {
            var titleMatch = Regex.Match(
                body,
                @"(?:tạo|thêm|viết|nhắc)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+|các\s+|những\s+|danh\s+sách\s+|\d+\s+)?(?:công\s*việc|todo|việc\s*cần\s*làm|nhiệm\s*vụ|đầu\s*việc)(?:\s+(?:mới|sau(?:\s*đây)?|này))*(?:\s*(?:tên|nội\s*dung))?\s*(?:là|:)?\s*(?<title>.+)$",
                RegexOptions.IgnoreCase);
            var todoBody = titleMatch.Success ? titleMatch.Groups["title"].Value.Trim() : body;
            todoBody = Regex.Replace(todoBody, @"^sau\s+là\s+", string.Empty, RegexOptions.IgnoreCase).Trim();

            var splitItems = SplitMultipleTodos(todoBody, draft.TodoPriority, isPluralCue, priorityOverrides);
            if (splitItems.Count >= 2)
            {
                draft.TodoItems = splitItems;
                draft.TodoTitle = splitItems[0].Title;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(draft.TodoDueDate) &&
                    TryExtractVietnameseDateTime(ref todoBody, request.ClientNowIso, out var dueIso))
                {
                    draft.TodoDueDate = dueIso;
                }

                if (string.IsNullOrWhiteSpace(draft.TodoTitle) && titleMatch.Success)
                {
                    var title = StripLeadingFieldFiller(CleanPhrase(todoBody));
                    if (!string.IsNullOrWhiteSpace(title))
                        draft.TodoTitle = title;
                }
            }
        }

        if (draft.TodoItems is { Count: > 0 } && string.IsNullOrWhiteSpace(draft.TodoTitle))
        {
            draft.TodoTitle = draft.TodoItems[0].Title;
        }

        ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false);
    }

    private static List<(string Target, int Priority)> ExtractPerItemPriorityOverrides(ref string body)
    {
        var overrides = new List<(string Target, int Priority)>();
        var matches = PerItemPriorityOverrideRegex.Matches(body);
        if (matches.Count == 0)
            return overrides;

        for (var i = matches.Count - 1; i >= 0; i--)
        {
            var m = matches[i];
            var target = CleanPhrase(m.Groups["target"].Value);
            var prio = ParsePriorityKeyword(m.Groups["lvl"].Value);
            if (!string.IsNullOrWhiteSpace(target) && prio.HasValue)
            {
                overrides.Insert(0, (target, prio.Value));
                body = (body[..m.Index] + " " + body[(m.Index + m.Length)..]).Trim();
            }
        }

        body = Regex.Replace(body, @"\s+", " ").Trim();
        return overrides;
    }

    private static int? ParsePriorityKeyword(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var norm = RemoveDiacritics(raw).ToLowerInvariant().Trim();
        if (norm is "khan cap" or "rat cao" or "urgent") return 4;
        if (norm is "cao" or "high") return 3;
        if (norm is "trung binh" or "vua" or "medium") return 2;
        if (norm is "thap" or "low") return 1;
        return null;
    }

    private static List<VoiceDraftTodoDraftItem> SplitMultipleTodos(
        string text,
        int? inheritedPriority,
        bool isPluralCue = false,
        List<(string Target, int Priority)>? priorityOverrides = null)
    {
        var result = new List<VoiceDraftTodoDraftItem>();
        if (string.IsNullOrWhiteSpace(text))
            return result;

        var matches = TodoOrdinalMarkerRegex.Matches(text);
        if (matches.Count >= 2)
        {
            for (var i = 0; i < matches.Count; i++)
            {
                var start = matches[i].Index + matches[i].Length;
                var end = i + 1 < matches.Count ? matches[i + 1].Index : text.Length;
                if (end <= start) continue;

                AddSplitTodoItem(result, text[start..end].Trim().Trim(',', ';', '.'), inheritedPriority);
            }

            if (result.Count >= 2)
                return ApplyPriorityOverrides(result, priorityOverrides);

            result.Clear();
        }

        var secondaryParts = Regex.Split(
            text,
            @"\s*;\s*|\s*,\s*(?=(?:công\s*việc|todo|đầu\s*việc|nhiệm\s*vụ)\b)",
            RegexOptions.IgnoreCase);

        if (secondaryParts.Length >= 2)
        {
            foreach (var part in secondaryParts)
            {
                var segment = Regex.Replace(
                    part.Trim(),
                    @"^(?:công\s*việc|todo|đầu\s*việc|nhiệm\s*vụ)\s*(?:(?:là\b|:|-)\s*)?",
                    "",
                    RegexOptions.IgnoreCase);
                AddSplitTodoItem(result, segment, inheritedPriority);
            }
            if (result.Count >= 2)
                return ApplyPriorityOverrides(result, priorityOverrides);
            result.Clear();
        }

        var commaParts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (commaParts.Length >= 2)
        {
            for (var i = 0; i < commaParts.Length; i++)
            {
                var part = commaParts[i];
                if (i == commaParts.Length - 1)
                {
                    var vaMatch = Regex.Match(part, @"^(?<a>.+?)\s+và\s+(?<b>.+)$", RegexOptions.IgnoreCase);
                    if (vaMatch.Success)
                    {
                        AddSplitTodoItem(result, vaMatch.Groups["a"].Value, inheritedPriority);
                        AddSplitTodoItem(result, vaMatch.Groups["b"].Value, inheritedPriority);
                        continue;
                    }
                }
                AddSplitTodoItem(result, part, inheritedPriority);
            }
            if (result.Count >= 2)
                return ApplyPriorityOverrides(result, priorityOverrides);
            result.Clear();
        }

        var repeatedTokenSplit = TrySplitByRepeatedLeadingToken(text);
        if (repeatedTokenSplit.Count >= 2)
        {
            foreach (var segment in repeatedTokenSplit)
                AddSplitTodoItem(result, segment, inheritedPriority);
            if (result.Count >= 2)
                return ApplyPriorityOverrides(result, priorityOverrides);
            result.Clear();
        }

        if (isPluralCue)
        {
            var conjParts = Regex.Split(text, @"\s+và\s+", RegexOptions.IgnoreCase);
            if (conjParts.Length >= 2)
            {
                foreach (var part in conjParts)
                    AddSplitTodoItem(result, part, inheritedPriority);
                if (result.Count >= 2)
                    return ApplyPriorityOverrides(result, priorityOverrides);
            }
        }

        return new List<VoiceDraftTodoDraftItem>();
    }

    private static List<string> TrySplitByRepeatedLeadingToken(string text)
    {
        var head = text.Trim();
        string? tail = null;

        var vaMatch = Regex.Match(head, @"^(?<head>.+)\s+và\s+(?<tail>.+)$", RegexOptions.IgnoreCase);
        if (vaMatch.Success)
        {
            head = vaMatch.Groups["head"].Value.Trim();
            tail = vaMatch.Groups["tail"].Value.Trim();
        }

        var firstWordMatch = Regex.Match(head, @"^(?<w>\p{L}{2,})\b");
        if (!firstWordMatch.Success)
            return [];

        var firstToken = firstWordMatch.Groups["w"].Value;
        if (SplitStopwords.Contains(firstToken) || SplitStopwords.Contains(RemoveDiacritics(firstToken)))
            return [];

        var occurrences = Regex.Matches(
            head,
            $@"(?<![\p{{L}}\d]){Regex.Escape(firstToken)}(?![\p{{L}}\d])",
            RegexOptions.IgnoreCase);
        if (occurrences.Count < 2)
            return [];

        var parts = new List<string>();
        for (var i = 0; i < occurrences.Count; i++)
        {
            var start = occurrences[i].Index;
            var end = i + 1 < occurrences.Count ? occurrences[i + 1].Index : head.Length;
            var slice = head[start..end].Trim().Trim(',', ';', '.');
            var wordCount = slice.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            if (wordCount < 2)
                return [];
            parts.Add(slice);
        }

        if (!string.IsNullOrWhiteSpace(tail))
            parts.Add(tail);

        return parts;
    }

    private static List<VoiceDraftTodoDraftItem> ApplyPriorityOverrides(
        List<VoiceDraftTodoDraftItem> items,
        List<(string Target, int Priority)>? overrides)
    {
        if (overrides is null || overrides.Count == 0)
            return items;

        foreach (var (target, priority) in overrides)
        {
            var normTarget = RemoveDiacritics(target).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(normTarget)) continue;

            foreach (var item in items)
            {
                var normTitle = RemoveDiacritics(item.Title).ToLowerInvariant();
                if (normTitle.Equals(normTarget, StringComparison.Ordinal) ||
                    normTitle.Contains(normTarget, StringComparison.Ordinal))
                {
                    item.Priority = priority;
                }
            }
        }

        return items;
    }

    private static void AddSplitTodoItem(
        List<VoiceDraftTodoDraftItem> result,
        string rawSegment,
        int? inheritedPriority)
    {
        if (string.IsNullOrWhiteSpace(rawSegment))
            return;

        var priority = ExtractTodoPriority(ref rawSegment) ?? inheritedPriority;
        var cleaned = CleanPhrase(rawSegment);
        if (string.IsNullOrWhiteSpace(cleaned))
            return;

        result.Add(new VoiceDraftTodoDraftItem
        {
            Title = cleaned,
            Priority = priority,
            DueDate = null
        });
    }

    public static void ExtractUpdateTodo(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var body = text.Trim();
        var isPriorityFieldUpdate = Regex.IsMatch(
            body,
            @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:mức\s*độ(?:\s*ưu\s*tiên)?|độ\s*ưu\s*tiên|ưu\s*tiên)\s+",
            RegexOptions.IgnoreCase);

        var match = Regex.Match(
            body,
            @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:(?:mức\s*độ(?:\s*ưu\s*tiên)?|độ\s*ưu\s*tiên|ưu\s*tiên|tên|tiêu\s*đề|hạn(?:\s*hoàn\s*thành)?)\s+(?:của\s+)?)?(?:công\s*việc|todo|việc)\s+(?<target>.+?)(?:\s+(?:lại\s+thành|thành|sang|tên\s*mới|là)\s+(?<newval>.+))?$",
            RegexOptions.IgnoreCase);

        if (match.Success)
        {
            var targetTodoName = CleanPhrase(match.Groups["target"].Value);
            var newVal = match.Groups["newval"].Success ? CleanPhrase(match.Groups["newval"].Value) : string.Empty;

            if (!string.IsNullOrWhiteSpace(newVal))
            {
                var prioMatch = StandalonePriorityRegex.Match(newVal);
                if (prioMatch.Success)
                {
                    draft.TodoPriority = ParsePriorityKeyword(prioMatch.Groups["lvl"].Value);
                }
                else if (TryExtractVietnameseDateTime(ref newVal, request.ClientNowIso, out var dueIso) &&
                         string.IsNullOrWhiteSpace(newVal))
                {
                    draft.TodoDueDate = dueIso;
                }
                else if (!isPriorityFieldUpdate)
                {
                    var extractedPrio = ExtractTodoPriority(ref newVal);
                    if (extractedPrio.HasValue)
                        draft.TodoPriority = extractedPrio;

                    var cleanNewTitle = StripLeadingFieldFiller(CleanPhrase(newVal));
                    if (!string.IsNullOrWhiteSpace(cleanNewTitle))
                        draft.TodoTitle = cleanNewTitle;
                }
            }

            if (!draft.TodoPriority.HasValue)
                draft.TodoPriority = ExtractTodoPriority(ref targetTodoName);

            if (!string.IsNullOrWhiteSpace(targetTodoName))
                draft.SearchQuery = targetTodoName;

            if (request.Todos is { Count: > 0 } && !string.IsNullOrWhiteSpace(targetTodoName))
            {
                var norm = RemoveDiacritics(targetTodoName);
                var hit = request.Todos.FirstOrDefault(t =>
                              RemoveDiacritics(t.Title).Equals(norm, StringComparison.OrdinalIgnoreCase))
                          ?? request.Todos.FirstOrDefault(t =>
                              RemoveDiacritics(t.Title).Contains(norm, StringComparison.OrdinalIgnoreCase));
                if (hit is not null)
                {
                    draft.TodoId = hit.Id;
                    draft.TargetId = hit.NoteId;
                }
                else
                {
                    warnings.Add($"Không tìm thấy công việc nào khớp \"{targetTodoName}\".");
                }
            }
        }
        else if (!draft.TodoPriority.HasValue)
        {
            draft.TodoPriority = ExtractTodoPriority(ref body);
        }

        ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false);
    }

    public static string? NormalizeTodoFilterStatus(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var norm = RemoveDiacritics(raw).ToLowerInvariant().Trim();
        return norm switch
        {
            "done" or "completed" or "da hoan thanh" or "da xong" or "hoan thanh" => "done",
            "open" or "pending" or "incomplete" or "chua hoan thanh" or "chua xong" or "dang lam" or "dang mo" => "open",
            "overdue" or "qua han" or "tre han" => "overdue",
            "all" or "moi trang thai" or "tat ca" or "tat ca trang thai" => "all",
            _ => null
        };
    }

    public static void ExtractFilterTodos(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        draft.NavigatePath = "/todos";
        var working = text.Trim();

        var noteMatch = Regex.Match(
            working,
            @"\b(?:trong|của|thuộc|ở|theo)\s+(?:ghi\s*chú|khi\s*chú|note)\s+(?<note>.+?)(?=\s*(?:,?\s*(?:là\b|đã\b|chưa\b|quá\s*hạn|trễ\s*hạn|trạng\s*thái|ưu\s*tiên|mức\s*độ|sắp\s*xếp|tăng\s*dần|giảm\s*dần|$)))",
            RegexOptions.IgnoreCase);
        if (noteMatch.Success)
        {
            var noteName = CleanPhrase(noteMatch.Groups["note"].Value);
            if (!string.IsNullOrWhiteSpace(noteName))
            {
                draft.TargetType = "note";
                draft.TargetName = noteName;
                ResolveTargetFromContext("note", draft, null, request.Notes, warnings, requireManage: false, preferBestMatch: true);
            }
            working = (working[..noteMatch.Index] + " " + working[(noteMatch.Index + noteMatch.Length)..]).Trim();
        }

        var lower = working.ToLowerInvariant();
        var isReset = Regex.IsMatch(lower, @"\b(xóa\s*bộ\s*lọc|xoá\s*bộ\s*lọc|bỏ\s*lọc|đặt\s*lại\s*bộ\s*lọc)\b");

        if (isReset)
        {
            draft.TodoFilterStatus = "all";
            draft.TodoFilterPriority = 0;
            draft.SearchQuery = "";
        }
        else
        {
            if (Regex.IsMatch(lower, @"\b(mọi\s*trạng\s*thái|tất\s*cả\s*(?:các\s*)?trạng\s*thái)\b"))
                draft.TodoFilterStatus = "all";
            else if (Regex.IsMatch(lower, @"\b(chưa\s*(?:hoàn\s*thành|xong|làm)|đang\s*(?:mở|làm)|còn\s*lại)\b"))
                draft.TodoFilterStatus = "open";
            else if (Regex.IsMatch(lower, @"\b(quá\s*hạn|trễ\s*hạn)\b"))
                draft.TodoFilterStatus = "overdue";
            else if (Regex.IsMatch(lower, @"\b(đã\s*(?:hoàn\s*thành|xong)|hoàn\s*thành)\b"))
                draft.TodoFilterStatus = "done";

            if (Regex.IsMatch(lower, @"\b(mọi\s*(?:mức\s*độ\s*)?ưu\s*tiên|tất\s*cả\s*(?:mức\s*độ\s*)?ưu\s*tiên)\b"))
            {
                draft.TodoFilterPriority = 0;
            }
            else
            {
                var body = working;
                var prio = ExtractTodoPriority(ref body);
                if (!prio.HasValue)
                {
                    if (Regex.IsMatch(lower, @"\b(khẩn\s*cấp|rất\s*cao|urgent)\b")) prio = 4;
                    else if (Regex.IsMatch(lower, @"\b(cao|high)\b")) prio = 3;
                    else if (Regex.IsMatch(lower, @"\b(trung\s*bình|vừa|medium)\b")) prio = 2;
                    else if (Regex.IsMatch(lower, @"\b(thấp|low)\b")) prio = 1;
                }
                if (prio.HasValue)
                    draft.TodoFilterPriority = prio.Value;
            }

            var kwMatch = Regex.Match(
                working,
                @"(?:từ\s*khóa|theo\s*tên|có\s*tên|tên\s*(?:là|:)|chứa)\s*(?:là|:)?\s*(?<kw>.+?)(?=\s*(?:,?\s*(?:trạng\s*thái|ưu\s*tiên|mức\s*độ|sắp\s*xếp|$)))",
                RegexOptions.IgnoreCase);
            if (kwMatch.Success)
            {
                var kw = StripLeadingFieldFiller(CleanPhrase(kwMatch.Groups["kw"].Value));
                if (!string.IsNullOrWhiteSpace(kw))
                    draft.SearchQuery = kw;
            }
        }

        if (Regex.IsMatch(lower, @"\b(ngày\s*tạo)\b"))
            draft.TodoSortBy = "createdAt";
        else if (Regex.IsMatch(lower, @"\b(theo\s*hạn|hạn\s*hoàn\s*thành|deadline)\b"))
            draft.TodoSortBy = "dueDate";

        if (Regex.IsMatch(lower, @"\b(giảm\s*dần|mới\s*nhất)\b"))
            draft.TodoSortDirection = "desc";
        else if (Regex.IsMatch(lower, @"\b(tăng\s*dần|sớm\s*nhất|cũ\s*nhất)\b"))
            draft.TodoSortDirection = "asc";

        if (!isReset &&
            draft.TodoFilterStatus is null &&
            !draft.TodoFilterPriority.HasValue &&
            string.IsNullOrWhiteSpace(draft.TodoSortBy) &&
            string.IsNullOrWhiteSpace(draft.TodoSortDirection) &&
            !draft.TargetId.HasValue &&
            string.IsNullOrWhiteSpace(draft.SearchQuery))
        {
            var leftover = LeadingPolitePrefixRegex.Replace(working, string.Empty).Trim();
            leftover = Regex.Replace(
                leftover,
                @"^(?:lọc|filter|tìm(?:\s*kiếm)?|xem|hiển\s*thị)\s+(?:(?:lịch\s*công\s*việc|công\s*việc|todo|theo|có)\s+)*",
                string.Empty,
                RegexOptions.IgnoreCase).Trim();
            leftover = CleanPhrase(leftover);
            if (!string.IsNullOrWhiteSpace(leftover))
                draft.SearchQuery = leftover;
        }
    }

    private static void ExtractCreateWallet(string text, VoiceDraftPayload draft)
    {
        var lower = text.ToLowerInvariant();

        if (Regex.IsMatch(lower, @"\b(usd|đô\s*la|đô)\b"))
            draft.WalletCurrency = "USD";
        else if (Regex.IsMatch(lower, @"\b(eur|euro)\b"))
            draft.WalletCurrency = "EUR";
        else if (Regex.IsMatch(lower, @"\b(vnd|vnđ|việt\s*nam\s*đồng|đồng)\b"))
            draft.WalletCurrency = "VND";

        if (Regex.IsMatch(lower, @"\b(personal|cá\s*nhân)\b"))
            draft.WalletType = "Personal";
        else if (Regex.IsMatch(lower, @"\b(shared|chia\s*sẻ|nhóm|chung|gia\s*đình)\b") &&
                 Regex.IsMatch(lower, @"loại\s*(?:ví)?\s*(?:là\s*)?(shared|chia\s*sẻ|nhóm|chung)"))
            draft.WalletType = "Shared";
        else if (Regex.IsMatch(lower, @"\b(tiền\s*mặt|cash)\b"))
            draft.WalletType = "Cash";
        else if (Regex.IsMatch(lower, @"\b(ngân\s*hàng|bank|thẻ)\b"))
            draft.WalletType = "Bank";

        if (Regex.IsMatch(lower, @"không\s+cho\s+phép\s+(?:số\s+dư\s+)?âm"))
            draft.WalletAllowNegativeBalance = false;
        else if (Regex.IsMatch(lower, @"cho\s+phép\s+(?:số\s+dư\s+)?âm"))
            draft.WalletAllowNegativeBalance = true;

        var balMatch = Regex.Match(
            text,
            @"số\s*dư(?:\s*ban\s*đầu)?(?:\s*là)?\s*(?<num>[\d.,]+\s*(?:triệu|tr|nghìn|ngàn|k|tỷ)?)",
            RegexOptions.IgnoreCase);
        if (balMatch.Success)
            draft.WalletInitialBalance = ParseVietnameseAmount(balMatch.Groups["num"].Value);

        var budMatch = Regex.Match(
            text,
            @"ngân\s*sách(?:\s*(?:hàng\s*)?tháng)?(?:\s*là)?\s*(?<num>[\d.,]+\s*(?:triệu|tr|nghìn|ngàn|k|tỷ)?)",
            RegexOptions.IgnoreCase);
        if (budMatch.Success)
            draft.WalletMonthlyBudget = ParseVietnameseAmount(budMatch.Groups["num"].Value);

        var descMatch = Regex.Match(
            text,
            @"mô\s*tả(?:\s*là|:)?\s*(?<desc>.+?)(?=\s*(?:,?\s*(?:số\s*dư|loại|tiền\s*tệ|đơn\s*vị|ngân\s*sách|cho\s*phép|$)))",
            RegexOptions.IgnoreCase);
        if (descMatch.Success)
            draft.WalletDescription = StripLeadingFieldFiller(CleanPhrase(descMatch.Groups["desc"].Value));

        var nameMatch = Regex.Match(
            text,
            @"(?:tên\s*(?:ví)?\s*(?:là|:)?|(?:tạo|thêm|mở)\s+(?:cho\s+(?:tôi|mình|em|anh|chị)\s+)?(?:một\s+|1\s+)?(?:ví|quỹ|wallet)(?:\s+mới)?)\s+(?<name>.+?)(?=\s*(?:,?\s*(?:với\s+)?(?:số\s*dư|loại\s*ví|tiền\s*tệ|đơn\s*vị|ngân\s*sách|mô\s*tả|cho\s*phép|không\s*cho\s*phép|$)))",
            RegexOptions.IgnoreCase);
        if (nameMatch.Success)
        {
            var candidate = StripLeadingFieldFiller(CleanPhrase(nameMatch.Groups["name"].Value));
            if (!string.IsNullOrWhiteSpace(candidate) &&
                !Regex.IsMatch(candidate, @"^(vnd|vnđ|usd|eur|đồng)$", RegexOptions.IgnoreCase))
            {
                draft.WalletName = candidate;
            }
        }
    }

    public static void ExtractUpdateWallet(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var targetMatch = Regex.Match(
            text,
            @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:(?:tiêu\s*đề|tên|mô\s*tả|loại|tiền\s*tệ)\s+(?:của\s+)?)?(?:ví|quỹ|wallet)\s+(?<target>.+?)(?=\s+(?:thành|tên|tiêu\s*đề|loại|tiền\s*tệ|mô\s*tả|$))",
            RegexOptions.IgnoreCase);
        if (targetMatch.Success && string.IsNullOrWhiteSpace(draft.TargetName))
        {
            var candidate = CleanPhrase(targetMatch.Groups["target"].Value);
            if (!Regex.IsMatch(candidate, @"^(này|hiện\s*tại)$", RegexOptions.IgnoreCase))
                draft.TargetName = candidate;
        }

        if (string.IsNullOrWhiteSpace(draft.WalletName))
        {
            var directNameMatch = Regex.Match(
                text,
                @"(?:sửa|chỉnh\s*sửa|cập\s*nhật|đổi)\s+(?:(?:tiêu\s*đề|tên)\s+(?:của\s+)?)?(?:ví|quỹ|wallet)\s+.+?\s+(?:thành|là)\s+(?<val>.+?)(?=\s*(?:,?\s*(?:và\s+)?(?:loại|tiền\s*tệ|mô\s*tả)|$))",
                RegexOptions.IgnoreCase);
            var nameMatch = directNameMatch.Success
                ? directNameMatch
                : Regex.Match(
                    text,
                    @"(?:tên|tiêu\s*đề)(?:\s*ví)?(?:\s*mới)?\s*(?:là|thành|:)\s+(?<val>.+?)(?=\s*(?:,?\s*(?:loại|tiền\s*tệ|mô\s*tả|$)))",
                    RegexOptions.IgnoreCase);
            if (nameMatch.Success)
                draft.WalletName = CleanPhrase(nameMatch.Groups["val"].Value);
        }

        if (string.IsNullOrWhiteSpace(draft.WalletDescription))
        {
            var descMatch = Regex.Match(text, @"mô\s*tả(?:\s*(?:mới)?(?:\s*là|thành|:))?\s+(?<val>.+)$", RegexOptions.IgnoreCase);
            if (descMatch.Success)
                draft.WalletDescription = CleanPhrase(descMatch.Groups["val"].Value);
        }

        ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: true, preferBestMatch: true);
    }

    public static void ExtractCreateTransaction(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        if (!draft.TransactionType.HasValue)
        {
            var lower = text.ToLowerInvariant();
            if (Regex.IsMatch(lower, @"\b(thu\s*nhập|khoản\s*thu|giao\s*dịch\s*thu|loại\s*thu|tiền\s*vào|nhận\s*lương|tiền\s*thưởng)\b|\bthu\s+(?!hồi\b|nhỏ\b|gọn\b|xếp\b)") ||
                Regex.IsMatch(lower, @"^\s*thu\b"))
            {
                draft.TransactionType = 1;
            }
            else if (Regex.IsMatch(lower, @"\b(chi\s*phí|chi\s*tiêu|khoản\s*chi|giao\s*dịch\s*chi|loại\s*chi|tiền\s*ra|tiêu|mua|trả)\b|\bchi\s+(?!tiết\b|nhánh\b|huy\b)") ||
                     Regex.IsMatch(lower, @"^\s*chi\b"))
            {
                draft.TransactionType = 2;
            }
        }

        var walletMatch = Regex.Match(
            text,
            @"\b(?:mở|vào|từ|trong|cho)\s+(?:ví|quỹ|wallet)\s+(?<target>.+?)(?=\s*(?:,?\s*(?:và\s+(?:tạo|thêm|ghi|chi|thu)|rồi\s+(?:tạo|thêm|ghi|chi|thu)|nội\s*dung|mô\s*tả|số\s*tiền|$)))",
            RegexOptions.IgnoreCase);
        if (walletMatch.Success && string.IsNullOrWhiteSpace(draft.TargetName))
        {
            var spoken = CleanPhrase(walletMatch.Groups["target"].Value);
            if (!Regex.IsMatch(spoken, @"^(này|hiện\s*tại|mới)$", RegexOptions.IgnoreCase))
                draft.TargetName = spoken;
        }

        var txClauseMatch = Regex.Match(
            text,
            @"(?:giao\s*dịch|khoản\s*thu|khoản\s*chi|thu\s*nhập|chi\s*tiêu|chi\s*phí)\b.*$",
            RegexOptions.IgnoreCase);
        var txClause = txClauseMatch.Success ? txClauseMatch.Value : text;

        var explicitDesc = Regex.Match(
            txClause,
            @"(?:nội\s*dung|mô\s*tả|ghi\s*chú|tên(?:\s*giao\s*dịch)?)(?:\s*là|:)?\s+(?<desc>.+?)(?=\s*(?:,?\s*(?:số\s*tiền|giá|hết|khoảng|tốn|vào\s*(?:ví|quỹ|wallet)|từ\s*(?:ví|quỹ|wallet)|trong\s*(?:ví|quỹ|wallet)|cho\s*(?:ví|quỹ|wallet)|loại(?:\s*giao\s*dịch)?\s*(?:là|:))|$))",
            RegexOptions.IgnoreCase);
        if (explicitDesc.Success && string.IsNullOrWhiteSpace(draft.TransactionDescription))
        {
            var rawExplicit = explicitDesc.Groups["desc"].Value.Trim();
            var trailingAmt = TransactionAmountRegex.Match(rawExplicit);
            if (trailingAmt.Success && trailingAmt.Index > 0 && string.IsNullOrWhiteSpace(rawExplicit[(trailingAmt.Index + trailingAmt.Length)..]))
                rawExplicit = rawExplicit[..trailingAmt.Index];

            var cleanedExplicit = StripLeadingFieldFiller(CleanPhrase(rawExplicit));
            if (!string.IsNullOrWhiteSpace(cleanedExplicit))
                draft.TransactionDescription = cleanedExplicit;
        }

        var amtMatch = TransactionAmountRegex.Match(txClause);
        if (amtMatch.Success)
        {
            if (!draft.TransactionAmount.HasValue)
                draft.TransactionAmount = ParseVietnameseAmount(amtMatch.Groups["num"].Value);

            if (string.IsNullOrWhiteSpace(draft.TransactionDescription))
            {
                var afterAmt = txClause[(amtMatch.Index + amtMatch.Length)..].Trim();
                afterAmt = Regex.Replace(afterAmt, @"^(?:đồng|vnđ|vnd|usd|đ|\$)(?=$|[\s,.;:!?)])\s*", string.Empty, RegexOptions.IgnoreCase).Trim();
                afterAmt = Regex.Replace(afterAmt, @"\b(?:vào|từ|trong|cho)\s+(?:ví|quỹ|wallet)\s+.+$", string.Empty, RegexOptions.IgnoreCase).Trim();
                afterAmt = Regex.Replace(afterAmt, @"^(?:với\s+)?(?:nội\s*dung|mô\s*tả|ghi\s*chú|tên|tiền|cho|để|mua)\s*(?:là|:)?\s*", string.Empty, RegexOptions.IgnoreCase).Trim();
                afterAmt = StripLeadingFieldFiller(CleanPhrase(afterAmt));
                if (!string.IsNullOrWhiteSpace(afterAmt))
                {
                    draft.TransactionDescription = afterAmt;
                }
                else
                {
                    var beforeAmt = txClause[..amtMatch.Index].Trim();
                    beforeAmt = Regex.Replace(beforeAmt, @"\b(?:vào|từ|trong|cho)\s+(?:ví|quỹ|wallet)\s+.+$", string.Empty, RegexOptions.IgnoreCase).Trim();
                    beforeAmt = Regex.Replace(
                        beforeAmt,
                        @"^(?:(?:tạo|thêm|ghi|báo)\s+)?(?:giao\s*dịch|khoản\s*(?:chi|thu)|chi\s*tiêu|chi\s*phí|thu\s*nhập)?\s*(?:(?:loại(?:\s*giao\s*dịch)?\s*(?:là|:)?\s*)?(?:chi\s*phí|chi\s*tiêu|khoản\s*chi|thu\s*nhập|khoản\s*thu|chi|thu)\b\s*)*",
                        string.Empty,
                        RegexOptions.IgnoreCase).Trim();
                    beforeAmt = Regex.Replace(
                        beforeAmt,
                        @"\s*(?:có\s+)?(?:(?:số\s*tiền|giá|hết|khoảng|tốn)(?:\s*(?:là|:))?|(?:là|:))\s*$",
                        string.Empty,
                        RegexOptions.IgnoreCase).Trim();
                    var cleanedBefore = StripLeadingFieldFiller(CleanPhrase(beforeAmt));
                    if (!string.IsNullOrWhiteSpace(cleanedBefore))
                        draft.TransactionDescription = cleanedBefore;
                }
            }
        }

        ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: false);

        // Fallback: scan transcript for any known wallet name (handles STT quirks like "mợ với 7 tháng 12")
        if (!draft.TargetId.HasValue && request.Wallets is { Count: > 0 })
        {
            var normFull = NormalizeForMatch(text, stripEntityPrefix: false);
            var matchedWallet = request.Wallets
                .Select(w => new { Wallet = w, NormName = NormalizeForMatch(w.Name, stripEntityPrefix: true) })
                .Where(x => x.NormName.Length >= 2 &&
                            Regex.IsMatch(normFull, $@"(?<!\S){Regex.Escape(x.NormName)}(?!\S)", RegexOptions.IgnoreCase))
                .OrderByDescending(x => x.NormName.Length)
                .FirstOrDefault();

            if (matchedWallet is not null)
            {
                draft.TargetId = matchedWallet.Wallet.Id;
                draft.TargetName = matchedWallet.Wallet.Name;
                warnings.RemoveAll(w => w.StartsWith("Không tìm thấy ví nào khớp", StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    private static void ExtractUpdateTransaction(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        ExtractCreateTransaction(text, draft, request, warnings);
        if (request.Transactions is { Count: > 0 } && !string.IsNullOrWhiteSpace(draft.TransactionDescription))
        {
            var norm = RemoveDiacritics(draft.TransactionDescription);
            var hit = request.Transactions.FirstOrDefault(tx =>
                RemoveDiacritics(tx.Description).Contains(norm, StringComparison.OrdinalIgnoreCase));
            if (hit is not null)
            {
                draft.TransactionId = hit.Id;
                draft.TargetId = hit.WalletId;
            }
        }
    }

    private static void ExtractCreateTransfer(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var amtMatch = TransactionAmountRegex.Match(text);
        if (amtMatch.Success)
            draft.TransferAmount = ParseVietnameseAmount(amtMatch.Groups["num"].Value);

        var fromMatch = Regex.Match(
            text,
            @"từ\s+(?:ví\s+)?(?<from>.+?)(?=\s+(?:sang|tới|đến|qua)\s+)",
            RegexOptions.IgnoreCase);
        if (fromMatch.Success)
            draft.FromWalletName = CleanPhrase(fromMatch.Groups["from"].Value);

        var toMatch = Regex.Match(
            text,
            @"(?:sang|tới|đến|qua)\s+(?:ví\s+)?(?<to>.+?)(?=\s*(?:,?\s*(?:số\s*tiền|nội\s*dung|mô\s*tả|\d|$)))",
            RegexOptions.IgnoreCase);
        if (toMatch.Success)
            draft.ToWalletName = CleanPhrase(toMatch.Groups["to"].Value);

        var descMatch = Regex.Match(
            text,
            @"(?:nội\s*dung|mô\s*tả|ghi\s*chú)(?:\s*là|:)?\s+(?<desc>.+)$",
            RegexOptions.IgnoreCase);
        if (descMatch.Success)
            draft.TransferDescription = StripLeadingFieldFiller(CleanPhrase(descMatch.Groups["desc"].Value));

        if (request.Wallets is { Count: > 0 })
        {
            var fromHit = TryMatchWalletByName(request.Wallets, draft.FromWalletName);
            if (fromHit is not null)
            {
                draft.FromWalletId = fromHit.Id;
                draft.FromWalletName = fromHit.Name;
                draft.TargetId = fromHit.Id;
            }

            var toHit = TryMatchWalletByName(request.Wallets, draft.ToWalletName);
            if (toHit is not null)
            {
                draft.ToWalletId = toHit.Id;
                draft.ToWalletName = toHit.Name;
            }
        }

        if (!draft.FromWalletId.HasValue)
        {
            ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: false);
            if (draft.TargetId.HasValue)
            {
                draft.FromWalletId = draft.TargetId;
                draft.FromWalletName = draft.TargetName;
            }
        }
    }

    private static VoiceDraftTargetItem? TryMatchWalletByName(
        List<VoiceDraftTargetItem> wallets,
        string? spokenName)
    {
        if (string.IsNullOrWhiteSpace(spokenName))
            return null;

        var normName = RemoveDiacritics(spokenName);
        return wallets.FirstOrDefault(w =>
            RemoveDiacritics(w.Name).Contains(normName, StringComparison.OrdinalIgnoreCase));
    }

    public static void ExtractUpdateProfile(string text, VoiceDraftPayload draft)
    {
        var nameMatch = Regex.Match(
            text,
            @"(?:họ\s*(?:và\s*)?tên|tên(?:\s*đầy\s*đủ)?)(?:\s*(?:mới|của\s*tôi))?(?:\s*(?:là|lại\s*thành|thành|:))?\s+(?<val>.+?)(?=\s*(?:,?\s*(?:và\s+)?(?:địa\s*chỉ|ngày\s*(?:tháng\s*năm\s*)?sinh|năm\s*sinh)|$))",
            RegexOptions.IgnoreCase);
        if (nameMatch.Success && string.IsNullOrWhiteSpace(draft.ProfileFullName))
        {
            var val = CleanPhrase(nameMatch.Groups["val"].Value);
            if (!Regex.IsMatch(val, @"^(của\s*tôi|hồ\s*sơ)$", RegexOptions.IgnoreCase) && !string.IsNullOrWhiteSpace(val))
                draft.ProfileFullName = val;
        }

        var addrMatch = Regex.Match(
            text,
            @"địa\s*chỉ(?:\s*(?:mới|của\s*tôi|hiện\s*tại))?(?:\s*(?:là|lại\s*thành|thành(?!\s*(?:phố|p\.?))|:))?\s+(?<val>.+?)(?=\s*(?:,?\s*(?:và\s+)?(?:họ\s*(?:và\s*)?tên|tên(?:\s*đầy\s*đủ)?|ngày\s*(?:tháng\s*năm\s*)?sinh|năm\s*sinh)|$))",
            RegexOptions.IgnoreCase);
        if (addrMatch.Success && string.IsNullOrWhiteSpace(draft.ProfileAddress))
        {
            var val = CleanPhrase(addrMatch.Groups["val"].Value);
            if (!string.IsNullOrWhiteSpace(val))
                draft.ProfileAddress = val;
        }

        if (string.IsNullOrWhiteSpace(draft.ProfileDateOfBirth))
        {
            var dobMatch = Regex.Match(
                text,
                @"(?<d>\d{1,2})\s*[/-]\s*(?<m>\d{1,2})\s*[/-]\s*(?<y>\d{4})");
            if (!dobMatch.Success)
            {
                dobMatch = Regex.Match(
                    text,
                    @"(?:ngày\s*)?(?<d>\d{1,2})\s+(?:tháng\s+)?(?<m>\d{1,2})\s+(?:năm\s+)?(?<y>\d{4})",
                    RegexOptions.IgnoreCase);
            }
            if (dobMatch.Success &&
                TryFormatIsoDate(
                    dobMatch.Groups["y"].Value,
                    dobMatch.Groups["m"].Value,
                    dobMatch.Groups["d"].Value,
                    out var isoDob))
            {
                draft.ProfileDateOfBirth = isoDob;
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
        ResolveTargetFromContext(isWallet ? "wallet" : "note", draft, request.CurrentPath, items, warnings, requireManage: true);
    }

    public static void ResolveTargetFromContext(
        string targetType,
        VoiceDraftPayload draft,
        string? currentPath,
        List<VoiceDraftTargetItem>? items,
        List<string> warnings,
        bool requireManage = true,
        bool preferBestMatch = false)
    {
        if (items is null || items.Count == 0)
        {
            draft.TargetId = null;
            if (!string.IsNullOrWhiteSpace(draft.TargetName))
                warnings.Add($"Không tìm thấy {(targetType == "wallet" ? "ví" : "ghi chú")} nào khớp \"{draft.TargetName}\".");
            return;
        }

        if (draft.TargetId.HasValue)
        {
            var existing = items.FirstOrDefault(x => x.Id == draft.TargetId.Value);
            if (existing is not null)
            {
                if (requireManage && !existing.CanManage)
                {
                    warnings.Add($"Bạn không có quyền quản lý/chia sẻ \"{existing.Name}\".");
                    draft.TargetId = null;
                }
                else
                {
                    draft.TargetName = existing.Name;
                }
                return;
            }
            draft.TargetId = null;
        }

        if (!string.IsNullOrWhiteSpace(draft.TargetName))
        {
            var candidates = FindMatchingTargets(items, draft.TargetName);
            var eligible = requireManage ? candidates.Where(x => x.CanManage).ToList() : candidates;
            if (eligible.Count == 1)
            {
                draft.TargetId = eligible[0].Id;
                draft.TargetName = eligible[0].Name;
                return;
            }

            if (eligible.Count > 1)
            {
                if (preferBestMatch)
                {
                    var best = eligible
                        .OrderBy(x => NormalizeForMatch(x.Name, stripEntityPrefix: true).Length)
                        .First();
                    draft.TargetId = best.Id;
                    draft.TargetName = best.Name;
                    return;
                }

                warnings.Add($"Tìm thấy {eligible.Count} mục khớp \"{draft.TargetName}\". Vui lòng chọn chính xác trong bản nháp.");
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

        if (!string.IsNullOrWhiteSpace(currentPath))
        {
            var prefix = targetType == "wallet" ? "/wallets/" : "/notes/";
            if (currentPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var segment = currentPath[prefix.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (Guid.TryParse(segment, out var pathId))
                {
                    var match = items.FirstOrDefault(x => x.Id == pathId);
                    if (match is not null && (!requireManage || match.CanManage))
                    {
                        draft.TargetId = match.Id;
                        draft.TargetName = match.Name;
                    }
                    else if (match is not null)
                    {
                        warnings.Add($"Bạn không có quyền quản lý/chia sẻ \"{match.Name}\" đang mở.");
                    }
                }
            }
        }
    }

    private static List<VoiceDraftTargetItem> FindMatchingTargets(
        List<VoiceDraftTargetItem> items,
        string targetName)
    {
        var normTarget = NormalizeForMatch(targetName, stripEntityPrefix: true);
        var rawNormTarget = NormalizeForMatch(targetName, stripEntityPrefix: false);

        var exact = items.Where(x =>
        {
            var cand = NormalizeForMatch(x.Name, stripEntityPrefix: true);
            var rawCand = NormalizeForMatch(x.Name, stripEntityPrefix: false);
            return cand.Equals(normTarget, StringComparison.OrdinalIgnoreCase) ||
                   rawCand.Equals(rawNormTarget, StringComparison.OrdinalIgnoreCase);
        }).ToList();

        if (exact.Count > 0 || string.IsNullOrWhiteSpace(normTarget))
            return exact;

        var substringMatches = items.Where(x =>
        {
            var cand = NormalizeForMatch(x.Name, stripEntityPrefix: true);
            return cand.Contains(normTarget, StringComparison.OrdinalIgnoreCase) ||
                   (cand.Length >= 2 && normTarget.Contains(cand, StringComparison.OrdinalIgnoreCase));
        }).ToList();

        if (substringMatches.Count > 0)
            return substringMatches;

        var queryTokens = normTarget.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (queryTokens.Length == 0)
            return [];

        return items.Where(x =>
        {
            var candTokens = NormalizeForMatch(x.Name, stripEntityPrefix: true)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return queryTokens.All(qt => candTokens.Any(ct => ct.Contains(qt, StringComparison.OrdinalIgnoreCase)));
        }).ToList();
    }

    public static void ResolveTodoFromContext(
        VoiceDraftPayload draft,
        List<VoiceDraftTodoItem>? todos,
        List<VoiceDraftTargetItem>? notes,
        List<string> warnings)
    {
        var query = draft.SearchQuery ?? draft.TodoTitle;
        if (todos is null || todos.Count == 0)
        {
            draft.TodoId = null;
            draft.TargetId = null;
            if (!string.IsNullOrWhiteSpace(query))
                warnings.Add($"Không tìm thấy công việc \"{query}\".");
            return;
        }

        if (draft.TodoId.HasValue)
        {
            var matchedById = todos.FirstOrDefault(t => t.Id == draft.TodoId.Value);
            if (matchedById is not null)
            {
                draft.TodoTitle = matchedById.Title;
                draft.TargetType = "note";
                draft.TargetId = matchedById.NoteId;
                draft.TargetName = notes?.FirstOrDefault(n => n.Id == matchedById.NoteId)?.Name;
                return;
            }
            draft.TodoId = null;
            draft.TargetId = null;
        }

        if (string.IsNullOrWhiteSpace(query))
            return;

        var normQuery = NormalizeForMatch(query, stripEntityPrefix: true);
        var exact = todos.Where(t => NormalizeForMatch(t.Title, stripEntityPrefix: true).Equals(normQuery, StringComparison.OrdinalIgnoreCase)).ToList();
        var candidates = exact.Count > 0
            ? exact
            : todos.Where(t =>
            {
                var titleNorm = NormalizeForMatch(t.Title, stripEntityPrefix: true);
                return titleNorm.Contains(normQuery, StringComparison.OrdinalIgnoreCase) ||
                       (titleNorm.Length >= 2 && normQuery.Contains(titleNorm, StringComparison.OrdinalIgnoreCase));
            }).ToList();

        if (candidates.Count > 0)
        {
            var best = candidates
                .OrderBy(t => NormalizeForMatch(t.Title, stripEntityPrefix: true).Length)
                .First();
            draft.TodoId = best.Id;
            draft.TodoTitle = best.Title;
            draft.TargetType = "note";
            draft.TargetId = best.NoteId;
            draft.TargetName = notes?.FirstOrDefault(n => n.Id == best.NoteId)?.Name;
            return;
        }

        draft.TodoId = null;
        draft.TargetId = null;
        warnings.Add($"Không tìm thấy công việc \"{query}\".");
    }

    public static void ResolveTrashNoteFromContext(
        VoiceDraftPayload draft,
        List<VoiceDraftTargetItem>? trashNotes,
        List<string> warnings)
    {
        var query = draft.TargetName ?? draft.SearchQuery;
        if (trashNotes is null || trashNotes.Count == 0)
        {
            draft.TargetId = null;
            draft.NavigatePath = null;
            warnings.Add(string.IsNullOrWhiteSpace(query)
                ? "Thùng rác hiện đang trống, không có ghi chú để khôi phục."
                : $"Không tìm thấy ghi chú \"{query}\" trong thùng rác.");
            return;
        }

        if (draft.TargetId.HasValue)
        {
            var existing = trashNotes.FirstOrDefault(x => x.Id == draft.TargetId.Value);
            if (existing is not null)
            {
                draft.TargetType = "note";
                draft.TargetName = existing.Name;
                draft.NavigatePath = "/notes/trash";
                return;
            }
            draft.TargetId = null;
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            draft.NavigatePath = "/notes/trash";
            return;
        }

        ResolveTargetFromContext("note", draft, null, trashNotes, warnings, requireManage: false, preferBestMatch: true);
        draft.NavigatePath = draft.TargetId.HasValue ? "/notes/trash" : null;
        if (!draft.TargetId.HasValue && warnings.Count == 0)
            warnings.Add($"Không tìm thấy ghi chú \"{query}\" trong thùng rác.");
    }

    public static void ResolveTransactionFromContext(
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var transactions = request.Transactions;
        if (transactions is null || transactions.Count == 0)
        {
            draft.TransactionId = null;
            draft.TargetId = null;
            warnings.Add("Hiện chưa có giao dịch nào để hiển thị.");
            return;
        }

        if (draft.TransactionId.HasValue)
        {
            var byId = transactions.FirstOrDefault(x => x.Id == draft.TransactionId.Value);
            if (byId is not null)
            {
                AssignMatchedTransaction(draft, byId, request.Wallets);
                return;
            }
            draft.TransactionId = null;
            draft.TargetId = null;
        }

        if (!draft.TargetId.HasValue && !string.IsNullOrWhiteSpace(draft.TargetName))
        {
            ResolveTargetFromContext("wallet", draft, null, request.Wallets, warnings, requireManage: false, preferBestMatch: true);
            if (!draft.TargetId.HasValue)
            {
                draft.TransactionId = null;
                return;
            }
        }

        IEnumerable<VoiceDraftTransactionItem> queryable = transactions
            .OrderByDescending(x => x.TransactionDate ?? DateTime.MinValue);

        if (draft.TargetId.HasValue)
        {
            queryable = queryable.Where(x => x.WalletId == draft.TargetId.Value);
        }

        if (draft.TransactionType.HasValue)
        {
            queryable = queryable.Where(x => x.Type == draft.TransactionType.Value);
        }

        var keyword = draft.SearchQuery;
        if (!string.IsNullOrWhiteSpace(keyword) && draft.FindLatest != true)
        {
            var normKw = NormalizeForMatch(keyword, stripEntityPrefix: false);
            var filtered = queryable.Where(x =>
            {
                var descNorm = NormalizeForMatch(x.Description, stripEntityPrefix: false);
                return descNorm.Contains(normKw, StringComparison.OrdinalIgnoreCase) ||
                       (draft.TransactionAmount.HasValue && x.Amount == draft.TransactionAmount.Value);
            }).ToList();

            if (filtered.Count > 0)
            {
                AssignMatchedTransaction(draft, filtered[0], request.Wallets);
                return;
            }

            draft.TransactionId = null;
            draft.TargetId = null;
            warnings.Add($"Không tìm thấy giao dịch nào khớp \"{keyword}\".");
            return;
        }

        var first = queryable.FirstOrDefault();
        if (first is not null)
        {
            AssignMatchedTransaction(draft, first, request.Wallets);
            return;
        }

        draft.TransactionId = null;
        warnings.Add("Không tìm thấy giao dịch phù hợp.");
    }

    private static void AssignMatchedTransaction(
        VoiceDraftPayload draft,
        VoiceDraftTransactionItem tx,
        List<VoiceDraftTargetItem>? wallets)
    {
        draft.TargetType = "wallet";
        draft.TargetId = tx.WalletId;
        draft.TargetName = wallets?.FirstOrDefault(w => w.Id == tx.WalletId)?.Name;
        draft.TransactionId = tx.Id;
        draft.TransactionAmount = tx.Amount;
        draft.TransactionType = tx.Type;
        draft.TransactionDescription = tx.Description;
    }

    public static void ExtractNavigate(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var norm = NormalizeForMatch(text, stripEntityPrefix: false);

        if (WalletSettingsViewRegex.IsMatch(text) || NavigateWalletSettingsRegex.IsMatch(text))
        {
            var tab = norm.Contains("chuyen tien")
                ? "transfers"
                : (norm.Contains("hoat dong") || norm.Contains("nhat ky") || norm.Contains("audit"))
                    ? "audit"
                    : "members";
            draft.WalletSettingsTab = tab;

            var nameMatch = Regex.Match(
                text,
                @"(?:thành\s*viên|chuyển\s*tiền|hoạt\s*động|cài\s*đặt|quản\s*lý|audit\s*log)\s+(?:(?:của|trong|ở)\s+)?(?:ví|quỹ|wallet)\s+(?<name>.+)$",
                RegexOptions.IgnoreCase);
            if (nameMatch.Success && string.IsNullOrWhiteSpace(draft.TargetName))
            {
                var candidate = CleanPhrase(nameMatch.Groups["name"].Value);
                if (!Regex.IsMatch(candidate, @"^(này|hiện\s*tại|đang\s*mở)$", RegexOptions.IgnoreCase))
                    draft.TargetName = candidate;
            }

            draft.TargetType = "wallet";
            ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: false, preferBestMatch: true);
            if (!draft.TargetId.HasValue && string.IsNullOrWhiteSpace(draft.TargetName) && request.Wallets?.Count == 1)
            {
                draft.TargetId = request.Wallets[0].Id;
                draft.TargetName = request.Wallets[0].Name;
            }

            if (draft.TargetId.HasValue)
            {
                draft.NavigatePath = $"/wallets/{draft.TargetId.Value}/settings?tab={tab}";
                return;
            }

            draft.NavigatePath = null;
            return;
        }

        var staticPage = TryResolveStaticPage(norm);
        draft.NavigatePath = staticPage.Path;
        draft.TargetName = staticPage.TargetName;
    }

    private static (string Path, string TargetName) TryResolveStaticPage(string norm)
    {
        foreach (var (keywords, path, targetName) in StaticNavRoutes)
        {
            if (keywords.Any(norm.Contains))
                return (path, targetName);
        }

        if (Regex.IsMatch(norm, @"\b(vi|vi ca nhan|tat ca vi|cac vi|wallet|trang tri)\b"))
            return ("/wallets", "Ví cá nhân");

        return ("/dashboard", "Dashboard");
    }

    private static bool TryInferOpenEntityIntent(
        string transcript,
        VoiceDraftRequest request,
        VoiceDraftPayload draft,
        List<string> warnings,
        out string inferredIntent)
    {
        inferredIntent = "unknown";
        if (QuestionSentenceRegex.IsMatch(transcript) || !OpenVerbPrefixRegex.IsMatch(transcript))
            return false;

        var afterOpen = OpenVerbPrefixRegex.Replace(transcript.Trim(), string.Empty).Trim();
        var candidate = Regex.Replace(afterOpen, @"^(?:ví|quỹ|quý|phí|wallet|ghi\s*chú|khi\s*chú|note|công\s*việc|todo)\s+", string.Empty, RegexOptions.IgnoreCase);
        candidate = CleanPhrase(candidate);
        if (candidate.Length < 2)
            return false;

        if (request.Wallets is { Count: > 0 } && FindMatchingTargets(request.Wallets, candidate).Count > 0)
        {
            inferredIntent = "open_wallet";
            draft.TargetType = "wallet";
            draft.TargetName = candidate;
            draft.SearchQuery = candidate;
            ResolveTargetFromContext("wallet", draft, null, request.Wallets, warnings, requireManage: false, preferBestMatch: true);
            if (draft.TargetId.HasValue)
                draft.NavigatePath = $"/wallets/{draft.TargetId.Value}";
            return true;
        }

        if (request.Notes is { Count: > 0 } && FindMatchingTargets(request.Notes, candidate).Count > 0)
        {
            inferredIntent = "open_note";
            draft.TargetType = "note";
            draft.TargetName = candidate;
            draft.SearchQuery = candidate;
            ResolveTargetFromContext("note", draft, null, request.Notes, warnings, requireManage: false, preferBestMatch: true);
            if (draft.TargetId.HasValue)
                draft.NavigatePath = $"/notes/{draft.TargetId.Value}";
            return true;
        }

        return false;
    }

    private static string ExtractOpenTargetName(string text, string entityPrefixPattern)
    {
        var afterOpen = OpenVerbPrefixRegex.Replace(text.Trim(), string.Empty).Trim();
        var name = Regex.Replace(afterOpen, entityPrefixPattern, string.Empty, RegexOptions.IgnoreCase);
        name = Regex.Replace(name, @"^(?:tên(?:\s*là)?|có\s*tên(?:\s*là)?|tiêu\s*đề(?:\s*là)?|là|:)\s+", string.Empty, RegexOptions.IgnoreCase);
        return CleanPhrase(name);
    }

    private static void ExtractOpenWallet(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var name = ExtractOpenTargetName(text, @"^(?:ví|quỹ|quý|phí|wallet)\s*");

        if (!string.IsNullOrWhiteSpace(name))
        {
            draft.TargetName = name;
            draft.SearchQuery = name;
        }

        ResolveTargetFromContext("wallet", draft, null, request.Wallets, warnings, requireManage: false, preferBestMatch: true);
        if (draft.TargetId.HasValue)
            draft.NavigatePath = $"/wallets/{draft.TargetId.Value}";
    }

    private static void ExtractOpenNote(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var name = ExtractOpenTargetName(text, @"^(?:ghi\s*chú|khi\s*chú|note)\s*");

        if (!string.IsNullOrWhiteSpace(name))
        {
            draft.TargetName = name;
            draft.SearchQuery = name;
        }

        ResolveTargetFromContext("note", draft, null, request.Notes, warnings, requireManage: false, preferBestMatch: true);
        if (draft.TargetId.HasValue)
            draft.NavigatePath = $"/notes/{draft.TargetId.Value}";
    }

    private static void ExtractOpenTodo(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var title = ExtractOpenTargetName(text, @"^(?:công\s*việc|todo|việc\s*cần\s*làm|nhiệm\s*vụ)\s*");

        if (!string.IsNullOrWhiteSpace(title))
        {
            draft.TodoTitle = title;
            draft.SearchQuery = title;
        }

        ResolveTodoFromContext(draft, request.Todos, request.Notes, warnings);
    }

    private static void ExtractFindTransaction(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        if (Regex.IsMatch(text, @"\b(gần\s*đây\s*nhất|gần\s*nhất|mới\s*nhất|vừa\s*rồi|vừa\s*tạo|cuối\s*cùng)\b", RegexOptions.IgnoreCase))
            draft.FindLatest = true;

        var lower = text.ToLowerInvariant();
        if (Regex.IsMatch(lower, @"\b(khoản\s*thu|thu\s*nhập)\b"))
            draft.TransactionType = 1;
        else if (Regex.IsMatch(lower, @"\b(khoản\s*chi|chi\s*tiêu|chi\s*phí)\b"))
            draft.TransactionType = 2;

        var walletMatch = Regex.Match(text, @"\b(?:trong|của|ở)\s+(?:ví|quỹ|wallet)\s+(?<wallet>.+?)(?=\s+(?:gần|mới|về|với|$))", RegexOptions.IgnoreCase);
        if (walletMatch.Success)
        {
            var walletName = CleanPhrase(walletMatch.Groups["wallet"].Value);
            if (!string.IsNullOrWhiteSpace(walletName))
                draft.TargetName = walletName;
        }

        var kwMatch = Regex.Match(text, @"(?:tìm|xem|kiểm\s*tra|lọc)\s+(?:giao\s*dịch|khoản\s*thu|khoản\s*chi)\s+(?<kw>.+)$", RegexOptions.IgnoreCase);
        if (kwMatch.Success)
        {
            var kw = CleanPhrase(kwMatch.Groups["kw"].Value);
            kw = Regex.Replace(kw, @"\b(gần\s*đây\s*nhất|gần\s*nhất|mới\s*nhất|vừa\s*rồi|vừa\s*tạo|cuối\s*cùng)\b", string.Empty, RegexOptions.IgnoreCase).Trim();
            kw = Regex.Replace(kw, @"\b(?:trong|của|ở)\s+(?:ví|quỹ|wallet)\s+.+$", string.Empty, RegexOptions.IgnoreCase).Trim();
            kw = CleanPhrase(kw);
            if (!string.IsNullOrWhiteSpace(kw))
                draft.SearchQuery = kw;
        }

        ResolveTransactionFromContext(draft, request, warnings);
    }

    private static void ExtractRestoreNote(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var match = Regex.Match(
            text,
            @"(?:khôi\s*phục|phục\s*hồi|lấy\s*lại|restore)\s+(?:lại\s+)?(?:(?:cái|các)\s+)?(?:(?:ghi\s*chú|note)\s+)?(?<name>.+?)(?=\s*(?:trong\s*thùng\s*rác|từ\s*thùng\s*rác|ở\s*thùng\s*rác|$))",
            RegexOptions.IgnoreCase);

        if (match.Success)
        {
            var name = CleanPhrase(match.Groups["name"].Value);
            if (!string.IsNullOrWhiteSpace(name) &&
                !Regex.IsMatch(name, @"^(này|đó|vừa\s*xóa|trong\s*thùng\s*rác)$", RegexOptions.IgnoreCase))
            {
                draft.TargetName = name;
                draft.SearchQuery = name;
            }
        }

        ResolveTrashNoteFromContext(draft, request.TrashNotes, warnings);
    }

    public static void ExtractPinNote(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        if (!draft.NotePinAction.HasValue)
            draft.NotePinAction = !Regex.IsMatch(text, @"\b(bỏ\s*ghim|hủy\s*ghim|huỷ\s*ghim|gỡ\s*ghim|unpin)\b", RegexOptions.IgnoreCase);

        if (string.IsNullOrWhiteSpace(draft.TargetName))
        {
            var match = Regex.Match(
                text,
                @"(?:bỏ\s*ghim|hủy\s*ghim|huỷ\s*ghim|gỡ\s*ghim|unpin|ghim|pin|game)\s+(?:lại\s+)?(?:(?:cái|một|1)\s+)?(?:(?:ghi\s*chú|khi\s*chú|note)\s+)?(?<name>.+)$",
                RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var name = CleanPhrase(match.Groups["name"].Value);
                if (!string.IsNullOrWhiteSpace(name) &&
                    !Regex.IsMatch(name, @"^(này|hiện\s*tại|đang\s*mở)$", RegexOptions.IgnoreCase))
                {
                    draft.TargetName = name;
                    draft.SearchQuery = name;
                }
            }
        }

        ResolveTargetFromContext("note", draft, request.CurrentPath, request.Notes, warnings, requireManage: false, preferBestMatch: true);
        draft.NavigatePath = draft.TargetId.HasValue ? "/notes" : null;
    }

    public static void ExtractToggleTodo(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request)
    {
        var isUncomplete = Regex.IsMatch(
            text,
            @"\b(bỏ\s*đánh\s*dấu|bỏ\s*hoàn\s*thành|bỏ\s*tích|chưa\s*xong|chưa\s*hoàn\s*thành)\b",
            RegexOptions.IgnoreCase);
        draft.TodoCompleteAction ??= !isUncomplete;

        var body = LeadingPolitePrefixRegex.Replace(text.Trim(), string.Empty).Trim();
        body = Regex.Replace(
            body,
            @"^(?:bỏ\s*(?:đánh\s*dấu|hoàn\s*thành|tích)|đánh\s*dấu|tích(?:\s*chọn)?|hoàn\s*thành)(?:\s+(?:là\s+)?(?:đã\s*)?(?:hoàn\s*thành|xong|chưa\s*xong|chưa\s*hoàn\s*thành))?(?:\s+cho)?\s+",
            string.Empty,
            RegexOptions.IgnoreCase).Trim();

        // Remove trailing note specifier if user added "trong ghi chú X"
        var inNoteMatch = Regex.Match(
            body,
            @"\s+(?:trong|ở|của)\s+(?:ghi\s*chú|note)\s+(?<note>.+?)(?=\s+(?:là\s+)?(?:đã\s*)?(?:xong|hoàn\s*thành|chưa\s*xong)?$|$)",
            RegexOptions.IgnoreCase);
        if (inNoteMatch.Success && string.IsNullOrWhiteSpace(draft.TargetName))
        {
            draft.TargetName = CleanPhrase(inNoteMatch.Groups["note"].Value);
            body = body[..inNoteMatch.Index].Trim();
        }

        var rawParts = Regex.Split(
            body,
            @"\b(?:đã\s*)?(?:xong(?:\s*rồi)?|hoàn\s*thành)\s*(?:[,;]+|\s+(?:và|rồi)\s+|\s+(?=(?:các\s+)?(?:công\s*việc|việc|todo|nhiệm\s*vụ|ghi\s*chú|khi\s*chú|note)\b))|[,;]+|\s+và\s+(?=(?:công\s*việc|việc|todo|ghi\s*chú|khi\s*chú|note|mua|làm|nộp|soạn|đi|gửi|đọc|học)\b)",
            RegexOptions.IgnoreCase);

        var titles = new List<string>();
        foreach (var part in rawParts)
        {
            var item = part.Trim();
            if (string.IsNullOrWhiteSpace(item)) continue;

            item = Regex.Replace(
                item,
                @"^(?:đánh\s*dấu|tích(?:\s*chọn)?|hoàn\s*thành|bỏ\s*(?:đánh\s*dấu|hoàn\s*thành))?\s*(?:cho\s+)?(?:các\s+)?(?:công\s*việc|việc(?:\s*cần\s*làm)?|nhiệm\s*vụ|todo|ghi\s*chú|khi\s*chú|note)\s*(?:tên(?:\s*là)?|là|:)?\s*",
                string.Empty,
                RegexOptions.IgnoreCase).Trim();
            item = Regex.Replace(
                item,
                @"\s+(?:là\s+)?(?:đã\s*)?(?:xong(?:\s*rồi)?|hoàn\s*thành|chưa\s*xong|chưa\s*hoàn\s*thành)$",
                string.Empty,
                RegexOptions.IgnoreCase).Trim();
            item = StripLeadingFieldFiller(CleanPhrase(item));

            if (!string.IsNullOrWhiteSpace(item) && !titles.Contains(item, StringComparer.OrdinalIgnoreCase))
                titles.Add(item);
        }

        if (titles.Count > 0)
        {
            draft.TodoTitle = titles[0];
            draft.TodoTitles = titles;
        }

        if (request.Todos is { Count: > 0 } && titles.Count > 0)
        {
            var matchedIds = new List<Guid>();
            foreach (var t in titles)
            {
                var norm = RemoveDiacritics(t);
                var hit = request.Todos.FirstOrDefault(x => string.Equals(RemoveDiacritics(x.Title), norm, StringComparison.OrdinalIgnoreCase))
                          ?? request.Todos.FirstOrDefault(x => RemoveDiacritics(x.Title).Contains(norm, StringComparison.OrdinalIgnoreCase));
                if (hit is not null && !matchedIds.Contains(hit.Id))
                {
                    matchedIds.Add(hit.Id);
                    draft.TargetId ??= hit.NoteId;
                }
            }
            if (matchedIds.Count > 0)
            {
                draft.TodoId = matchedIds[0];
                draft.TodoIds = matchedIds;
            }
        }
    }

    public static void ExtractWalletReport(
        string text,
        VoiceDraftPayload draft,
        VoiceDraftRequest request,
        List<string> warnings)
    {
        var lower = text.ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(draft.ReportDomain))
        {
            if (Regex.IsMatch(lower, @"\b(ghi\s*chú|note)\b"))
                draft.ReportDomain = "notes";
            else if (Regex.IsMatch(lower, @"\b(công\s*việc|todo|việc\s*cần\s*làm)\b"))
                draft.ReportDomain = "todos";
            else if (Regex.IsMatch(lower, @"\b(giao\s*dịch|thu\s*chi)\b"))
                draft.ReportDomain = "transactions";
            else if (Regex.IsMatch(lower, @"\b(ví|quỹ|wallet|ngân\s*sách)\b"))
                draft.ReportDomain = "wallets";
        }

        var extractedDates = ExtractIsoDatesInOrder(text);
        if (string.IsNullOrWhiteSpace(draft.ReportFromDate) && extractedDates.Count >= 1)
            draft.ReportFromDate = extractedDates[0];
        if (string.IsNullOrWhiteSpace(draft.ReportToDate) && extractedDates.Count >= 2)
            draft.ReportToDate = extractedDates[1];

        if (!string.IsNullOrWhiteSpace(draft.ReportFromDate) &&
            !string.IsNullOrWhiteSpace(draft.ReportToDate) &&
            string.CompareOrdinal(draft.ReportToDate, draft.ReportFromDate) < 0)
        {
            warnings.Add("Ngày kết thúc đang sớm hơn ngày bắt đầu, bạn có thể kiểm tra lại trên biểu đồ.");
        }

        if (string.IsNullOrWhiteSpace(draft.ReportPeriod))
        {
            if (!string.IsNullOrWhiteSpace(draft.ReportFromDate) && !string.IsNullOrWhiteSpace(draft.ReportToDate))
            {
                draft.ReportPeriod = "custom";
            }
            else if (Regex.IsMatch(lower, @"\b(tuần|7\s*ngày)\b"))
            {
                draft.ReportPeriod = "week";
            }
            else
            {
                var explicitYearMatch = Regex.Match(lower, @"\bnăm\s+(?<y>20\d{2})\b");
                if (explicitYearMatch.Success)
                {
                    var y = explicitYearMatch.Groups["y"].Value;
                    draft.ReportFromDate ??= $"{y}-01-01";
                    draft.ReportToDate ??= $"{y}-12-31";
                    draft.ReportPeriod = "custom";
                }
                else if (Regex.IsMatch(lower, @"\bnăm\b"))
                {
                    draft.ReportPeriod = "year";
                }
                else if (Regex.IsMatch(lower, @"\btháng\b"))
                {
                    draft.ReportPeriod = "month";
                }
            }
        }

        var isNonWalletReport = draft.ReportDomain is "notes" or "todos";
        if (!isNonWalletReport && string.IsNullOrWhiteSpace(draft.TargetName))
        {
            var walletMatch = Regex.Match(
                text,
                @"\b(?:của|trong|ở|cho)\s+(?:ví|quỹ|wallet)\s+(?<target>.+?)(?=\s*(?:từ|đến|tới|theo|tháng|tuần|năm|$))",
                RegexOptions.IgnoreCase);
            if (walletMatch.Success)
            {
                var candidate = CleanPhrase(walletMatch.Groups["target"].Value);
                if (!string.IsNullOrWhiteSpace(candidate) &&
                    !Regex.IsMatch(candidate, @"^(này|hiện\s*tại|đang\s*mở)$", RegexOptions.IgnoreCase))
                {
                    draft.TargetName = candidate;
                }
            }
        }

        if (!isNonWalletReport)
        {
            ResolveTargetFromContext("wallet", draft, request.CurrentPath, request.Wallets, warnings, requireManage: false, preferBestMatch: true);

            if (!draft.TargetId.HasValue && string.IsNullOrWhiteSpace(draft.TargetName) && request.Wallets?.Count == 1)
            {
                draft.TargetId = request.Wallets[0].Id;
                draft.TargetName = request.Wallets[0].Name;
            }
        }

        if (!draft.TargetId.HasValue)
            draft.TargetType = null;
    }

    private static List<string> ExtractIsoDatesInOrder(string text)
    {
        var matches = new List<(int Index, string Iso)>();
        foreach (var regex in new[] { IsoDateRegex, SpokenDateRegex, NumericDateRegex })
        {
            foreach (Match m in regex.Matches(text))
            {
                if (TryFormatIsoDate(m.Groups["y"].Value, m.Groups["m"].Value, m.Groups["d"].Value, out var iso))
                    matches.Add((m.Index, iso));
            }
        }

        return matches
            .OrderBy(x => x.Index)
            .Select(x => x.Iso)
            .Distinct()
            .ToList();
    }

    private static bool TryFormatIsoDate(string yearStr, string monthStr, string dayStr, out string iso)
    {
        iso = string.Empty;
        if (!int.TryParse(yearStr, out var y) ||
            !int.TryParse(monthStr, out var m) ||
            !int.TryParse(dayStr, out var d))
        {
            return false;
        }

        if (y is < 1900 or > 2100 || m is < 1 or > 12)
            return false;

        if (d < 1 || d > DateTime.DaysInMonth(y, m))
            return false;

        iso = $"{y:D4}-{m:D2}-{d:D2}";
        return true;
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
                    list.Add(new("noteExpiresAt", "Thời hạn ghi chú", false, "Tùy chọn: đặt ngày giờ hết hạn trong tương lai."));
                if (string.IsNullOrWhiteSpace(draft.NoteColor))
                    list.Add(new("noteColor", "Màu nhãn ghi chú", false, "Tùy chọn: chọn màu thẻ để phân loại ghi chú."));
                break;

            case "update_note":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ghi chú cần sửa", true, "Chọn ghi chú cần chỉnh sửa."));
                if (string.IsNullOrWhiteSpace(draft.NoteTitle))
                    list.Add(new("noteTitle", "Tiêu đề mới", false, "Giữ tiêu đề hiện tại hoặc nhập tiêu đề mới."));
                if (string.IsNullOrWhiteSpace(draft.NoteContent))
                    list.Add(new("noteContent", "Nội dung mới", false, "Giữ nội dung hiện tại hoặc nhập nội dung mới."));
                break;

            case "share_note":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ghi chú cần chia sẻ", true, "Chọn ghi chú bạn sở hữu để mở form chia sẻ."));
                if (string.IsNullOrWhiteSpace(draft.ShareUsernameOrEmail))
                    list.Add(new("shareUsernameOrEmail", "Username hoặc Email", true, "Nhập username hoặc email người nhận."));
                if (!draft.NotePermission.HasValue)
                    list.Add(new("notePermission", "Quyền truy cập", true, "Chọn quyền: Viewer (1), Commenter (2) hoặc Editor (3)."));
                break;

            case "add_comment":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ghi chú để bình luận", true, "Chọn ghi chú muốn thêm bình luận."));
                if (string.IsNullOrWhiteSpace(draft.CommentContent))
                    list.Add(new("commentContent", "Nội dung bình luận", true, "Nhập nội dung bình luận."));
                break;

            case "update_comment":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ghi chú chứa bình luận", true, "Chọn ghi chú chứa bình luận cần sửa."));
                if (!draft.CommentId.HasValue)
                    list.Add(new("commentId", "Bình luận cần sửa", true, "Chọn bình luận của bạn để chỉnh sửa."));
                if (string.IsNullOrWhiteSpace(draft.CommentContent))
                    list.Add(new("commentContent", "Nội dung bình luận mới", true, "Nhập nội dung mới cho bình luận."));
                break;

            case "create_todo":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ghi chú gắn công việc", true, "Chọn ghi chú chứa công việc này."));
                if ((draft.TodoItems is null || draft.TodoItems.Count == 0) && string.IsNullOrWhiteSpace(draft.TodoTitle))
                    list.Add(new("todoTitle", "Tên công việc", true, "Nhập tên công việc cần làm."));
                if (!draft.TodoPriority.HasValue && (draft.TodoItems is null || draft.TodoItems.All(x => !x.Priority.HasValue)))
                    list.Add(new("todoPriority", "Mức độ ưu tiên", false, "Chọn mức độ: Thấp (1), Trung bình (2), Cao (3) hoặc Khẩn cấp (4)."));
                if (string.IsNullOrWhiteSpace(draft.TodoDueDate) && (draft.TodoItems is null || draft.TodoItems.All(x => string.IsNullOrWhiteSpace(x.DueDate))))
                    list.Add(new("todoDueDate", "Hạn hoàn thành", false, "Tùy chọn: đặt thời hạn hoàn thành trong tương lai."));
                break;

            case "update_todo":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ghi chú chứa công việc", true, "Chọn ghi chú chứa công việc cần sửa."));
                if (!draft.TodoId.HasValue)
                    list.Add(new("todoId", "Công việc cần sửa", true, "Chọn công việc cần chỉnh sửa."));
                if (string.IsNullOrWhiteSpace(draft.TodoTitle))
                    list.Add(new("todoTitle", "Tên công việc mới", false, "Nhập tên mới nếu muốn đổi tên."));
                break;

            case "create_wallet":
                if (string.IsNullOrWhiteSpace(draft.WalletName))
                    list.Add(new("walletName", "Tên ví", true, "Nhập tên ví (ví dụ: Ví chi tiêu, Quỹ nhóm)."));
                if (string.IsNullOrWhiteSpace(draft.WalletType))
                    list.Add(new("walletType", "Loại ví", true, "Chọn loại ví: Personal, Shared, Cash hoặc Bank."));
                if (string.IsNullOrWhiteSpace(draft.WalletCurrency))
                    list.Add(new("walletCurrency", "Tiền tệ", true, "Chọn đơn vị tiền tệ (ví dụ: VND, USD, EUR)."));
                if (!draft.WalletInitialBalance.HasValue)
                    list.Add(new("walletInitialBalance", "Số dư ban đầu", false, "Tùy chọn: nhập số dư khởi tạo cho ví (mặc định 0)."));
                if (!draft.WalletMonthlyBudget.HasValue)
                    list.Add(new("walletMonthlyBudget", "Ngân sách tháng", false, "Tùy chọn: đặt hạn mức chi tiêu hàng tháng."));
                if (string.IsNullOrWhiteSpace(draft.WalletDescription))
                    list.Add(new("walletDescription", "Mô tả ví", false, "Tùy chọn: ghi chú mục đích sử dụng của ví."));
                break;

            case "update_wallet":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ví cần chỉnh sửa", true, "Chọn ví bạn sở hữu để chỉnh sửa."));
                if (string.IsNullOrWhiteSpace(draft.WalletName))
                    list.Add(new("walletName", "Tên ví mới", false, "Giữ tên cũ hoặc nhập tên mới."));
                if (string.IsNullOrWhiteSpace(draft.WalletDescription))
                    list.Add(new("walletDescription", "Mô tả mới", false, "Tùy chọn cập nhật mô tả ví."));
                break;

            case "share_wallet":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ví cần chia sẻ", true, "Chọn ví bạn làm chủ để mở form chia sẻ."));
                if (string.IsNullOrWhiteSpace(draft.ShareUsernameOrEmail))
                    list.Add(new("shareUsernameOrEmail", "Username hoặc Email", true, "Nhập username hoặc email thành viên."));
                if (!draft.WalletRole.HasValue)
                    list.Add(new("walletRole", "Vai trò thành viên", true, "Chọn vai trò: Editor (2) hoặc Viewer (3)."));
                break;

            case "create_transaction":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ví ghi giao dịch", true, "Chọn ví cần thêm giao dịch."));
                if (!draft.TransactionType.HasValue)
                    list.Add(new("transactionType", "Loại giao dịch", true, "Chọn Thu nhập (1) hoặc Chi phí (2)."));
                if (!draft.TransactionAmount.HasValue || draft.TransactionAmount <= 0)
                    list.Add(new("transactionAmount", "Số tiền", true, "Nhập số tiền giao dịch lớn hơn 0."));
                if (string.IsNullOrWhiteSpace(draft.TransactionDescription))
                    list.Add(new("transactionDescription", "Nội dung giao dịch", true, "Nhập nội dung mô tả khoản thu/chi."));
                break;

            case "update_transaction":
                if (!draft.TargetId.HasValue)
                    list.Add(new("targetId", "Ví chứa giao dịch", true, "Chọn ví chứa giao dịch cần sửa."));
                if (!draft.TransactionId.HasValue)
                    list.Add(new("transactionId", "Giao dịch cần sửa", true, "Chọn giao dịch cần cập nhật trong ví."));
                break;

            case "create_transfer":
                if (!draft.FromWalletId.HasValue)
                    list.Add(new("fromWalletId", "Ví nguồn", true, "Chọn ví chuyển tiền đi."));
                if (!draft.ToWalletId.HasValue)
                    list.Add(new("toWalletId", "Ví đích", true, "Chọn ví nhận tiền (cùng tiền tệ)."));
                if (!draft.TransferAmount.HasValue || draft.TransferAmount <= 0)
                    list.Add(new("transferAmount", "Số tiền chuyển", true, "Nhập số tiền muốn chuyển."));
                if (string.IsNullOrWhiteSpace(draft.TransferDescription))
                    list.Add(new("transferDescription", "Mô tả chuyển tiền", false, "Tùy chọn: ghi chú lý do chuyển tiền."));
                break;

            case "update_profile":
                if (string.IsNullOrWhiteSpace(draft.ProfileFullName))
                    list.Add(new("profileFullName", "Họ và tên", false, "Nhập họ tên mới nếu muốn thay đổi."));
                if (string.IsNullOrWhiteSpace(draft.ProfileAddress))
                    list.Add(new("profileAddress", "Địa chỉ", false, "Nhập địa chỉ mới nếu muốn thay đổi."));
                if (string.IsNullOrWhiteSpace(draft.ProfileDateOfBirth))
                    list.Add(new("profileDateOfBirth", "Ngày sinh", false, "Chọn ngày sinh nếu muốn cập nhật."));
                break;
        }

        return list;
    }

    public static string BuildSummary(string intent, VoiceDraftPayload draft) => intent switch
    {
        "create_note" => $"Bản nháp tạo ghi chú{(string.IsNullOrWhiteSpace(draft.NoteTitle) ? "" : $": \"{draft.NoteTitle}\"")}",
        "update_note" => $"Mở form sửa ghi chú{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" \"{draft.TargetName}\"")}",
        "share_note" => $"Mở form chia sẻ ghi chú{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" \"{draft.TargetName}\"")}",
        "add_comment" => $"Nháp bình luận vào ghi chú{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" \"{draft.TargetName}\"")}",
        "update_comment" => $"Mở sửa bình luận{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" trong ghi chú \"{draft.TargetName}\"")}",
        "filter_todos" => BuildFilterTodosSummary(draft),
        "create_todo" => draft.TodoItems is { Count: > 1 }
            ? $"Bản nháp thêm {draft.TodoItems.Count} công việc: {string.Join(", ", draft.TodoItems.Select(x => $"\"{x.Title}\""))}"
            : $"Bản nháp thêm công việc{(string.IsNullOrWhiteSpace(draft.TodoTitle) ? "" : $": \"{draft.TodoTitle}\"")}",
        "update_todo" => $"Mở form sửa công việc{(string.IsNullOrWhiteSpace(draft.TodoTitle) ? "" : $": \"{draft.TodoTitle}\"")}",
        "create_wallet" => $"Bản nháp tạo ví{(string.IsNullOrWhiteSpace(draft.WalletName) ? "" : $": \"{draft.WalletName}\"")}",
        "update_wallet" => $"Mở form sửa ví{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" \"{draft.TargetName}\"")}",
        "share_wallet" => $"Mở form chia sẻ ví{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" \"{draft.TargetName}\"")}",
        "create_transaction" => $"Bản nháp giao dịch{(draft.TransactionAmount.HasValue ? $" {draft.TransactionAmount:N0}" : "")}",
        "update_transaction" => $"Mở form sửa giao dịch{(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" trong \"{draft.TargetName}\"")}",
        "create_transfer" => $"Bản nháp chuyển tiền{(draft.TransferAmount.HasValue ? $" {draft.TransferAmount:N0}" : "")}",
        "update_profile" => "Mở form cập nhật hồ sơ cá nhân",
        "navigate" => string.IsNullOrWhiteSpace(draft.NavigatePath)
            ? (string.IsNullOrWhiteSpace(draft.TargetName) ? "Không tìm thấy trang hoặc ví phù hợp." : $"Không tìm thấy ví \"{draft.TargetName}\".")
            : draft.WalletSettingsTab switch
            {
                "members" => $"Mở danh sách thành viên ví \"{draft.TargetName}\"",
                "transfers" => $"Mở danh sách chuyển tiền ví \"{draft.TargetName}\"",
                "audit" => $"Mở lịch sử hoạt động ví \"{draft.TargetName}\"",
                _ => $"Mở trang {(string.IsNullOrWhiteSpace(draft.TargetName) ? draft.NavigatePath : draft.TargetName)}"
            },
        "open_wallet" => draft.TargetId.HasValue
            ? $"Mở ví \"{draft.TargetName}\""
            : FormatNotFoundSummary("Không tìm thấy ví phù hợp.", "ví", draft.TargetName ?? draft.SearchQuery),
        "open_note" => draft.TargetId.HasValue
            ? $"Mở ghi chú \"{draft.TargetName}\""
            : FormatNotFoundSummary("Không tìm thấy ghi chú phù hợp.", "ghi chú", draft.TargetName ?? draft.SearchQuery),
        "open_todo" => draft.TodoId.HasValue
            ? $"Mở công việc \"{draft.TodoTitle}\""
            : FormatNotFoundSummary("Không tìm thấy công việc phù hợp.", "công việc", draft.SearchQuery ?? draft.TodoTitle),
        "find_transaction" => draft.TransactionId.HasValue
            ? $"Giao dịch {(draft.FindLatest == true ? "gần nhất" : "phù hợp")}: \"{(string.IsNullOrWhiteSpace(draft.TransactionDescription) ? "Giao dịch" : draft.TransactionDescription)}\" ({(draft.TransactionAmount ?? 0):N0}){(string.IsNullOrWhiteSpace(draft.TargetName) ? "" : $" trong \"{draft.TargetName}\"")}"
            : FormatNotFoundSummary("Không tìm thấy giao dịch phù hợp.", "giao dịch", draft.SearchQuery),
        "restore_note" => draft.TargetId.HasValue
            ? $"Mở thùng rác để bạn bấm Khôi phục ghi chú \"{draft.TargetName}\""
            : FormatNotFoundSummary("Không tìm thấy ghi chú trong thùng rác.", "ghi chú", draft.TargetName ?? draft.SearchQuery, " trong thùng rác"),
        "pin_note" => draft.TargetId.HasValue
            ? $"Mở danh sách ghi chú để bạn bấm {(draft.NotePinAction == false ? "Bỏ ghim" : "Ghim")} \"{draft.TargetName}\""
            : FormatNotFoundSummary("Không tìm thấy ghi chú để ghim.", "ghi chú", draft.TargetName ?? draft.SearchQuery),
        "view_wallet_report" => BuildReportSummary(draft),
        "unsupported" => UnsupportedActionMessage,
        _ => "Chưa xác định được thao tác từ giọng nói"
    };

    private static string FormatNotFoundSummary(
        string emptyFallback,
        string noun,
        string? query,
        string tail = "") =>
        string.IsNullOrWhiteSpace(query)
            ? emptyFallback
            : $"Không tìm thấy {noun} \"{query}\"{tail}.";

    private static string BuildFilterTodosSummary(VoiceDraftPayload draft)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(draft.TodoFilterStatus))
        {
            var statusLabel = draft.TodoFilterStatus switch
            {
                "done" => "Đã hoàn thành",
                "open" => "Chưa hoàn thành",
                "overdue" => "Quá hạn",
                "all" => "Mọi trạng thái",
                _ => draft.TodoFilterStatus
            };
            parts.Add($"trạng thái {statusLabel}");
        }
        if (draft.TodoFilterPriority.HasValue)
        {
            var prioLabel = draft.TodoFilterPriority.Value switch
            {
                4 => "Khẩn cấp",
                3 => "Cao",
                2 => "Trung bình",
                1 => "Thấp",
                0 => "Mọi ưu tiên",
                _ => $"P{draft.TodoFilterPriority.Value}"
            };
            parts.Add($"ưu tiên {prioLabel}");
        }
        if (!string.IsNullOrWhiteSpace(draft.TodoSortBy))
            parts.Add($"sắp xếp theo {(draft.TodoSortBy == "createdAt" ? "ngày tạo" : "hạn")}");
        if (!string.IsNullOrWhiteSpace(draft.TodoSortDirection))
            parts.Add(draft.TodoSortDirection == "desc" ? "giảm dần" : "tăng dần");
        if (!string.IsNullOrWhiteSpace(draft.TargetName))
            parts.Add($"ghi chú \"{draft.TargetName}\"");

        return parts.Count > 0
            ? $"Áp dụng bộ lọc trên trang Lịch công việc: {string.Join(", ", parts)}"
            : "Mở bộ lọc trên trang Lịch công việc";
    }

    private static bool TryExtractVietnameseDateTime(
        ref string body,
        string? clientNowIso,
        out string? isoDateTime)
    {
        isoDateTime = null;
        if (string.IsNullOrWhiteSpace(body))
            return false;

        var vnOffset = TimeSpan.FromHours(7);
        DateTimeOffset nowLocal;
        if (!string.IsNullOrWhiteSpace(clientNowIso) &&
            DateTimeOffset.TryParse(clientNowIso.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsedNow))
        {
            nowLocal = clientNowIso.Trim().EndsWith("Z", StringComparison.OrdinalIgnoreCase)
                ? parsedNow.ToOffset(vnOffset)
                : parsedNow;
        }
        else
        {
            nowLocal = DateTimeOffset.UtcNow.ToOffset(vnOffset);
        }

        var working = body;
        var hasTime = false;
        var hour = 0;
        var minute = 0;
        string? period = null;

        var timeMatch = ClockTimeRegex.Match(working);
        if (timeMatch.Success)
        {
            var sep = timeMatch.Groups["sep"].Value;
            if (!string.IsNullOrEmpty(sep) &&
                int.TryParse(timeMatch.Groups["h"].Value, out var hVal) &&
                hVal is >= 0 and <= 23)
            {
                var minRaw = timeMatch.Groups["m"].Value;
                var mVal = 0;
                var minOk = true;
                if (string.Equals(minRaw, "rưỡi", StringComparison.OrdinalIgnoreCase))
                {
                    mVal = 30;
                }
                else if (!string.IsNullOrEmpty(minRaw))
                {
                    minOk = int.TryParse(minRaw, out mVal) && mVal is >= 0 and <= 59;
                }

                if (minOk)
                {
                    hasTime = true;
                    hour = hVal;
                    minute = mVal;
                    period = !string.IsNullOrWhiteSpace(timeMatch.Groups["periodAfter"].Value)
                        ? timeMatch.Groups["periodAfter"].Value.ToLowerInvariant()
                        : !string.IsNullOrWhiteSpace(timeMatch.Groups["periodBefore"].Value)
                            ? timeMatch.Groups["periodBefore"].Value.ToLowerInvariant()
                            : null;

                    if (period is "chiều" or "tối" or "đêm" or "pm" && hour < 12)
                        hour += 12;
                    else if (period == "trưa" && hour < 11)
                        hour += 12;
                    else if (period is "sáng" or "am" && hour == 12)
                        hour = 0;

                    working = (working[..timeMatch.Index] + " " + working[(timeMatch.Index + timeMatch.Length)..]).Trim();
                }
            }
        }

        var hasDate = false;
        var targetDate = nowLocal.Date;

        var spokenDate = DayMonthYearSpokenRegex.Match(working);
        if (spokenDate.Success &&
            int.TryParse(spokenDate.Groups["d"].Value, out var sd) &&
            int.TryParse(spokenDate.Groups["m"].Value, out var sm))
        {
            var sy = spokenDate.Groups["y"].Success && int.TryParse(spokenDate.Groups["y"].Value, out var parsedSy)
                ? parsedSy
                : nowLocal.Year;
            if (sm is >= 1 and <= 12 && sd >= 1 && sd <= DateTime.DaysInMonth(sy, sm))
            {
                hasDate = true;
                targetDate = new DateTime(sy, sm, sd);
                working = (working[..spokenDate.Index] + " " + working[(spokenDate.Index + spokenDate.Length)..]).Trim();
            }
        }

        if (!hasDate)
        {
            var numDate = DayMonthNumericRegex.Match(working);
            if (numDate.Success &&
                int.TryParse(numDate.Groups["d"].Value, out var nd) &&
                int.TryParse(numDate.Groups["m"].Value, out var nm))
            {
                var ny = numDate.Groups["y"].Success && int.TryParse(numDate.Groups["y"].Value, out var parsedNy)
                    ? parsedNy
                    : nowLocal.Year;
                if (nm is >= 1 and <= 12 && nd >= 1 && nd <= DateTime.DaysInMonth(ny, nm))
                {
                    hasDate = true;
                    targetDate = new DateTime(ny, nm, nd);
                    working = (working[..numDate.Index] + " " + working[(numDate.Index + numDate.Length)..]).Trim();
                }
            }
        }

        if (!hasDate)
        {
            var relMatch = RelativeDateRegex.Match(working);
            if (relMatch.Success)
            {
                var rel = relMatch.Groups["rel"].Value.ToLowerInvariant();
                hasDate = true;
                if (rel.Contains("mốt") || rel.Contains("kia"))
                    targetDate = nowLocal.Date.AddDays(2);
                else if (rel.Contains("mai") || rel.Contains("sau"))
                    targetDate = nowLocal.Date.AddDays(1);
                else
                    targetDate = nowLocal.Date;

                working = (working[..relMatch.Index] + " " + working[(relMatch.Index + relMatch.Length)..]).Trim();
            }
        }

        if (!hasTime && !hasDate)
            return false;

        if (!hasTime)
        {
            hour = 9;
            minute = 0;
            if (targetDate == nowLocal.Date &&
                new DateTimeOffset(targetDate.Year, targetDate.Month, targetDate.Day, hour, minute, 0, nowLocal.Offset) <= nowLocal)
            {
                hour = 23;
                minute = 59;
            }
        }
        else if (period is null && hour is >= 1 and <= 11)
        {
            var candidateAm = new DateTimeOffset(targetDate.Year, targetDate.Month, targetDate.Day, hour, minute, 0, nowLocal.Offset);
            var candidatePm = new DateTimeOffset(targetDate.Year, targetDate.Month, targetDate.Day, hour + 12, minute, 0, nowLocal.Offset);
            if (targetDate == nowLocal.Date && candidateAm <= nowLocal && candidatePm > nowLocal)
            {
                hour += 12;
            }
        }

        if (hasTime && !hasDate)
        {
            var candidate = new DateTimeOffset(targetDate.Year, targetDate.Month, targetDate.Day, hour, minute, 0, nowLocal.Offset);
            if (candidate <= nowLocal)
                targetDate = targetDate.AddDays(1);
        }

        working = Regex.Replace(working, @"\b(?:vào\s+lúc|trong\s+ngày|vào\s+ngày|lúc|ngày)\s*$", string.Empty, RegexOptions.IgnoreCase);
        working = Regex.Replace(working, @"^(?:vào\s+lúc|trong\s+ngày|vào\s+ngày|lúc)\s+", string.Empty, RegexOptions.IgnoreCase);
        working = Regex.Replace(working, @"\s+", " ").Trim();

        body = working;
        isoDateTime = new DateTimeOffset(targetDate.Year, targetDate.Month, targetDate.Day, hour, minute, 0, nowLocal.Offset)
            .ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
        return true;
    }

    private static string BuildReportSummary(VoiceDraftPayload draft)
    {
        var domainLabel = draft.ReportDomain switch
        {
            "notes" => "Ghi chú",
            "todos" => "Công việc",
            "wallets" => "Ví",
            "transactions" => "Giao dịch",
            _ => "tổng quan"
        };
        var periodLabel = draft.ReportPeriod switch
        {
            "week" => " theo tuần",
            "month" => " theo tháng",
            "year" => " theo năm",
            "custom" => !string.IsNullOrWhiteSpace(draft.ReportFromDate) && !string.IsNullOrWhiteSpace(draft.ReportToDate)
                ? $" ({draft.ReportFromDate} → {draft.ReportToDate})"
                : "",
            _ => ""
        };
        var walletSuffix = !string.IsNullOrWhiteSpace(draft.TargetName) && draft.TargetId.HasValue
            ? $" cho \"{draft.TargetName}\""
            : "";

        return $"Mở báo cáo {domainLabel}{periodLabel}{walletSuffix}".Trim();
    }

    private static void ExtractNoteColorAndRecurring(ref string body, VoiceDraftPayload draft)
    {
        foreach (var (regex, hex) in NoteColorPatterns)
        {
            var m = regex.Match(body);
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
    }

    private static int? ExtractTodoPriority(ref string body)
    {
        foreach (var (regex, val) in TodoPriorityPatterns)
        {
            var m = regex.Match(body);
            if (m.Success)
            {
                body = (body[..m.Index] + " " + body[(m.Index + m.Length)..]).Trim();
                return val;
            }
        }
        return null;
    }

    private static string NormalizeSpokenEmail(string text)
    {
        var s = Regex.Replace(text, @"\s*(?:a\s*còng|a\s*móc|at)\s*", "@", RegexOptions.IgnoreCase);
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

        var numToken = Regex.Match(s, @"[\d.,]+").Value.TrimEnd('.', ',');
        if (string.IsNullOrWhiteSpace(numToken))
            return null;

        if (multiplier == 1m && Regex.IsMatch(numToken, @"^\d{1,3}([.,]\d{3})+$"))
            numToken = numToken.Replace(".", string.Empty).Replace(",", string.Empty);
        else
            numToken = numToken.Replace(",", ".");

        return decimal.TryParse(numToken, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? parsed * multiplier
            : null;
    }

    public static string StripLeadingFieldFiller(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var current = value.Trim();
        for (var i = 0; i < 4; i++)
        {
            var next = Regex.Replace(
                current,
                @"^(?:(?:loại(?:\s*giao\s*dịch)?\s*(?:là|:)?\s*)?(?:chi\s*phí|chi\s*tiêu|thu\s*nhập|khoản\s*chi|khoản\s*thu)(?=\s+(?:(?:với|có)\s+)?(?:nội\s*dung|mô\s*tả|ghi\s*chú|tên))|(?:(?:với|có)\s+)?(?:(?:nội\s*dung|mô\s*tả|ghi\s*chú|tiêu\s*đề|tên(?:\s*(?:giao\s*dịch|ghi\s*chú|công\s*việc|ví))?|chi\s*tiết)\s*(?:là|:)?|(?:là|về|rằng|:)))\s+",
                string.Empty,
                RegexOptions.IgnoreCase).Trim();
            if (string.Equals(next, current, StringComparison.Ordinal))
                break;
            current = next;
        }
        return CleanPhrase(current);
    }

    private static string CleanPhrase(string value) =>
        value.Trim().Trim(',', '.', ';', ':', '"', '\'').Trim();

    private static string NormalizeForMatch(string text, bool stripEntityPrefix)
    {
        var s = RemoveDiacritics(text).ToLowerInvariant();
        s = Regex.Replace(
            s,
            @"\b(?:ngay\s+)?0*(\d{1,2})\s*(?:thang|\/|-)\s*0*(\d{1,2})\b",
            m => $"{int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)}/{int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)}");

        if (stripEntityPrefix)
            s = Regex.Replace(s, @"^(?:vi|quy|wallet|ghi\s*chu|note|todo|cong\s*viec)\s+", string.Empty);

        s = Regex.Replace(s, @"\s+", " ").Trim();
        return s;
    }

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
