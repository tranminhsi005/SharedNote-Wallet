namespace SharedNote.Application.DTOs.Notes;

public sealed class CreateNoteRequest
{
    public string Title { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string? Color { get; init; }

    public DateTime? ExpiresAt { get; init; }

    public bool HasRecurringReminder { get; init; }
    public string? RecurrenceUnit { get; init; }
    public int? RecurrenceInterval { get; init; }
    public DateTime? RecurrenceAt { get; init; }
}
