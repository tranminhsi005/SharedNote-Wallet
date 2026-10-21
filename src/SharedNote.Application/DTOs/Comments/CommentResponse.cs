namespace SharedNote.Application.DTOs.Comments;

public sealed class CommentResponse
{
    public Guid Id { get; init; }

    public Guid NoteId { get; init; }

    public Guid UserId { get; init; }

    public string Username { get; init; } = string.Empty;

    public string? FullName { get; init; }

    public string Content { get; init; } = string.Empty;

    public bool CanEdit { get; init; }

    public bool CanDelete { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}
