using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IWalletRepository
{
    Task AddAsync(
        Wallet wallet,
        CancellationToken cancellationToken = default);

    Task<Wallet?> GetByIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task<List<Wallet>> GetAccessibleAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Wallet?> GetByIdForUpdateAsync(Guid id);
}