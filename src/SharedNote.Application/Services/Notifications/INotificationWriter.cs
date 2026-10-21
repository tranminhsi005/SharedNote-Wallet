using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Notifications;

public interface INotificationWriter
{
    Task NotifyAsync(
        Guid userId,
        NotificationType type,
        string title,
        string message,
        CancellationToken cancellationToken = default,
        Guid? noteId = null,
        Guid? commentId = null);
}
