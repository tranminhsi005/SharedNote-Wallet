using SharedNote.Application.DTOs.Notifications;

namespace SharedNote.Application.Services.Notifications;

public interface INotificationService
{
    Task<List<NotificationResponse>>
        GetMyNotificationsAsync(
            CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);
}