using SharedNote.Application.DTOs.Wallets.Transactions;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IWalletTransactionRepository
{
    Task<decimal> GetExpenseTotalAsync(Guid walletId, DateTime fromDate, DateTime toDate);
    Task AddAsync(WalletTransaction transaction);

    Task<WalletTransaction?> GetByIdAsync(Guid id);

    Task<WalletTransaction?> GetByIdForUpdateAsync(Guid id);

    Task<List<WalletTransaction>> GetByWalletIdAsync(Guid walletId);

    Task<(List<WalletTransaction> Items, int TotalItems)>
        GetPagedAsync( Guid walletId, GetWalletTransactionsRequest request);

    void Remove(WalletTransaction transaction);
}
