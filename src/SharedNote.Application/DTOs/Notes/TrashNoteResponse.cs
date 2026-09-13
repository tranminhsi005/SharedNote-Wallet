namespace SharedNote.Application.DTOs.Notes;

public sealed class TrashNoteResponse
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Color { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public DateTime DeletedAt { get; init; }
}