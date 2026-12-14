namespace SharedNote.Application.DTOs.Ai;

public sealed class VoiceDraftTargetItem
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool CanManage { get; init; }
}

public sealed class VoiceDraftRequest
{
    public string Transcript { get; init; } = string.Empty;
    public string? CurrentPath { get; init; }
    public List<VoiceDraftTargetItem>? Notes { get; init; }
    public List<VoiceDraftTargetItem>? Wallets { get; init; }
}

public sealed record VoiceDraftMissingField(
    string Field,
    string Label,
    bool Required,
    string Suggestion);

public sealed class VoiceDraftPayload
{
    public string? NoteTitle { get; set; }
    public string? NoteContent { get; set; }
    public string? NoteColor { get; set; }
    public string? NoteExpiresAt { get; set; }
    public bool? HasRecurringReminder { get; set; }
    public string? RecurrenceUnit { get; set; }
    public int? RecurrenceInterval { get; set; }
    public string? RecurrenceAt { get; set; }

    public string? WalletName { get; set; }
    public string? WalletType { get; set; }
    public string? WalletCurrency { get; set; }
    public decimal? WalletInitialBalance { get; set; }
    public bool? WalletAllowNegativeBalance { get; set; }
    public decimal? WalletMonthlyBudget { get; set; }
    public string? WalletDescription { get; set; }

    public string? TargetType { get; set; }
    public Guid? TargetId { get; set; }
    public string? TargetName { get; set; }
    public string? ShareUsernameOrEmail { get; set; }
    public int? NotePermission { get; set; }
    public int? WalletRole { get; set; }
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
