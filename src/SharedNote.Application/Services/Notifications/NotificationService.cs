using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Notifications;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;

namespace SharedNote.Application.Services.Notifications;

public sealed class NotificationService
    : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(
        INotificationRepository notificationRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository =
            notificationRepository;

        _currentUserService =
            currentUserService;

        _unitOfWork =
            unitOfWork;
    }

    public async Task<List<NotificationResponse>>
    GetMyNotificationsAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var notifications =
            await _notificationRepository
                .GetByUserIdAsync(
                    userId,
                    cancellationToken);

        var result =
            new List<NotificationResponse>();

        foreach (var notification in notifications)
        {
            result.Add(
                new NotificationResponse
                {
                    Id = notification.Id,
                    Type = notification.Type,
                    Title = notification.Title,
                    Message = notification.Message,
                    NoteId = notification.NoteId,
                    CommentId = notification.CommentId,
                    IsRead = notification.IsRead,
                    CreatedAt = notification.CreatedAt
                });
        }

        return result;
    }

    public async Task MarkAsReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var notification =
            await _notificationRepository.GetByIdAsync(
                notificationId,
                cancellationToken);

        if (notification is null ||
            notification.UserId != userId)
        {
            throw new NotFoundException(
                "Notification was not found.");
        }

        notification.MarkAsRead();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private Guid GetCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedException(
                "Authentication is required.");
        }

        var userId =
            _currentUserService.UserId;

        if (!userId.HasValue)
        {
            throw new UnauthorizedException(
                "Authentication is invalid.");
        }

        return userId.Value;
    }
}
