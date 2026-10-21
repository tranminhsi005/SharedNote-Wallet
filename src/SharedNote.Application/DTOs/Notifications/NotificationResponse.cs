using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Notifications;

public sealed class NotificationResponse
{
    public Guid Id { get; init; }

    public NotificationType Type { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public Guid? NoteId { get; init; }

    public Guid? CommentId { get; init; }

    public bool IsRead { get; init; }

    public DateTime CreatedAt { get; init; }
}
