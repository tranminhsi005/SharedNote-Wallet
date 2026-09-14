using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Sharing;

public sealed class SharedUserResponse
{
    public Guid UserId { get; init; }

    public string Username { get; init; } = string.Empty;

    public string? FullName { get; init; }

    public NotePermission Permission { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}