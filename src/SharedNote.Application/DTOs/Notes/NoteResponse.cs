namespace SharedNote.Application.DTOs.Notes;

public sealed class NoteResponse
{
    public Guid Id { get; init; }

    public Guid OwnerId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string? Color { get; init; }

    public bool IsPinned { get; init; }

    public bool IsArchived { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}