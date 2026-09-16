using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface INotificationRepository
{
    Task AddAsync(
        Notification notification,
        CancellationToken cancellationToken = default);

    Task<List<Notification>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);
}