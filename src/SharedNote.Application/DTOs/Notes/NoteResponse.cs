namespace SharedNote.Application.DTOs.Notes;

using SharedNote.Domain.Enums;

public sealed class NoteResponse
{
    public Guid Id { get; init; }

    public Guid OwnerId { get; init; }

    public NotePermission? Permission { get; init; }

    public bool IsOwner { get; init; }

    public bool CanManage { get; init; }

    public bool CanEdit { get; init; }

    public bool CanComment { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string? Color { get; init; }

    public bool IsPinned { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public DateTime? ExpiresAt { get; init; }

    public bool IsExpired { get; init; }
}
