namespace SharedNote.Application.DTOs.Notes;

public sealed class UpdateNoteRequest
{
    public string Title { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string? Color { get; init; }

    public DateTime? ExpiresAt { get; init; }
}
