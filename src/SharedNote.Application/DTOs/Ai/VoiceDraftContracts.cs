namespace SharedNote.Application.DTOs.Ai;

public sealed class VoiceDraftTargetItem
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool CanManage { get; init; }
}

public sealed class VoiceDraftTodoItem
{
    public Guid Id { get; init; }
    public Guid NoteId { get; init; }
    public string Title { get; init; } = string.Empty;
}

public sealed class VoiceDraftTransactionItem
{
    public Guid Id { get; init; }
    public Guid WalletId { get; init; }
    public string Description { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public int Type { get; init; }
    public DateTime? TransactionDate { get; init; }
}

public sealed class VoiceDraftCommentItem
{
    public Guid Id { get; init; }
    public Guid NoteId { get; init; }
    public string Content { get; init; } = string.Empty;
}

public sealed class VoiceDraftRequest
{
    public string Transcript { get; init; } = string.Empty;
    public string? CurrentPath { get; init; }
    public string? ClientNowIso { get; init; }
    public List<VoiceDraftTargetItem>? Notes { get; init; }
    public List<VoiceDraftTargetItem>? TrashNotes { get; init; }
    public List<VoiceDraftTargetItem>? Wallets { get; init; }
    public List<VoiceDraftTodoItem>? Todos { get; init; }
    public List<VoiceDraftTransactionItem>? Transactions { get; init; }
    public List<VoiceDraftCommentItem>? Comments { get; init; }
}

public sealed record VoiceDraftMissingField(
    string Field,
    string Label,
    bool Required,
    string Suggestion);

public sealed class VoiceDraftPayload
{
    // Notes
    public string? NoteTitle { get; set; }
    public string? NoteContent { get; set; }
    public string? NoteColor { get; set; }
    public string? NoteExpiresAt { get; set; }
    public bool? HasRecurringReminder { get; set; }
    public string? RecurrenceUnit { get; set; }
    public int? RecurrenceInterval { get; set; }
    public string? RecurrenceAt { get; set; }

    // Todos
    public Guid? TodoId { get; set; }
    public string? TodoTitle { get; set; }
    public int? TodoPriority { get; set; }
    public string? TodoDueDate { get; set; }

    // Comments
    public string? CommentContent { get; set; }

    // Wallets
    public string? WalletName { get; set; }
    public string? WalletType { get; set; }
    public string? WalletCurrency { get; set; }
    public decimal? WalletInitialBalance { get; set; }
    public bool? WalletAllowNegativeBalance { get; set; }
    public decimal? WalletMonthlyBudget { get; set; }
    public string? WalletDescription { get; set; }

    // Transactions
    public Guid? TransactionId { get; set; }
    public int? TransactionType { get; set; }
    public decimal? TransactionAmount { get; set; }
    public string? TransactionDescription { get; set; }

    // Transfers
    public Guid? FromWalletId { get; set; }
    public string? FromWalletName { get; set; }
    public Guid? ToWalletId { get; set; }
    public string? ToWalletName { get; set; }
    public decimal? TransferAmount { get; set; }
    public string? TransferDescription { get; set; }

    // Profile
    public string? ProfileFullName { get; set; }
    public string? ProfileAddress { get; set; }
    public string? ProfileDateOfBirth { get; set; }

    // Shared Target / Sharing / Navigation & Search
    public string? TargetType { get; set; }
    public Guid? TargetId { get; set; }
    public string? TargetName { get; set; }
    public string? ShareUsernameOrEmail { get; set; }
    public int? NotePermission { get; set; }
    public int? WalletRole { get; set; }
    public string? NavigatePath { get; set; }
    public string? SearchQuery { get; set; }
    public bool? FindLatest { get; set; }
    public bool? NotePinAction { get; set; }
    public string? WalletSettingsTab { get; set; }
    public string? ReportFromDate { get; set; }
    public string? ReportToDate { get; set; }
    public string? ReportDomain { get; set; }
    public string? ReportPeriod { get; set; }
    public List<VoiceDraftTodoDraftItem>? TodoItems { get; set; }

    // Extended interactive UI hints (SH Agent)
    public Guid? CommentId { get; set; }
    public Guid? NotificationId { get; set; }
    public bool? TodoCompleteAction { get; set; }
    public List<Guid>? TodoIds { get; set; }
    public List<string>? TodoTitles { get; set; }

    // Todo list/calendar filtering
    public string? TodoFilterStatus { get; set; }
    public int? TodoFilterPriority { get; set; }
    public string? TodoSortBy { get; set; }
    public string? TodoSortDirection { get; set; }
}

public class VoiceDraftTodoDraftItem
{
    public string Title { get; set; } = string.Empty;
    public int? Priority { get; set; }
    public string? DueDate { get; set; }
}

public sealed class VoiceDraftResponse
{
    public string Intent { get; init; } = "unknown";
    public string Transcript { get; init; } = string.Empty;
    public string Source { get; init; } = "fallback";
    public string Summary { get; init; } = string.Empty;
    public VoiceDraftPayload Draft { get; init; } = new();
    public List<VoiceDraftMissingField> MissingFields { get; init; } = [];
    public List<string> Warnings { get; init; } = [];
}
