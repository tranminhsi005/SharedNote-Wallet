using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Notifications;

public sealed class NotificationWriter
    : INotificationWriter
{
    private readonly INotificationRepository
        _notificationRepository;

    public NotificationWriter(
        INotificationRepository notificationRepository)
    {
        _notificationRepository =
            notificationRepository;
    }

    public async Task NotifyAsync(
        Guid userId,
        NotificationType type,
        string title,
        string message,
        CancellationToken cancellationToken = default,
        Guid? noteId = null,
        Guid? commentId = null)
    {
        var notification =
            new Notification(
                userId,
                type,
                title,
                message,
                noteId,
                commentId);

        await _notificationRepository.AddAsync(
            notification,
            cancellationToken);
    }
}
