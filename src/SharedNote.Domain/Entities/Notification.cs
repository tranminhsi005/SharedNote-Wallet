using SharedNote.Domain.Enums;

namespace SharedNote.Domain.Entities;

public class Notification
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public NotificationType Type { get; private set; }

    public string Title { get; private set; } = null!;

    public string Message { get; private set; } = null!;

    public Guid? NoteId { get; private set; }

    public Guid? CommentId { get; private set; }

    public bool IsRead { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public User User { get; private set; } = null!;

    private Notification()
    {
    }

    public Notification(
        Guid userId,
        NotificationType type,
        string title,
        string message,
        Guid? noteId = null,
        Guid? commentId = null)
    {
        Id = Guid.NewGuid();

        UserId = userId;
        Type = type;
        Title = title;
        Message = message;
        NoteId = noteId;
        CommentId = commentId;

        IsRead = false;
        CreatedAt = DateTime.UtcNow;
    }

    public void MarkAsRead()
    {
        IsRead = true;
    }
}
