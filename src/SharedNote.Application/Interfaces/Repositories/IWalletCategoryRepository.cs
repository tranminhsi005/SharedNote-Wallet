using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IWalletCategoryRepository
{
    Task<WalletCategory?> GetByIdAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);

    Task<List<WalletCategory>> GetByWalletIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(
        Guid walletId,
        string name,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        WalletCategory category,
        CancellationToken cancellationToken = default);

    void Remove(WalletCategory category);
}