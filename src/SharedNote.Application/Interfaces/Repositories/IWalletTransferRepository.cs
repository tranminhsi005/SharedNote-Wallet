using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IWalletTransferRepository
{
    Task AddAsync(WalletTransfer transfer);

    Task<WalletTransfer?> GetByIdAsync(Guid id);

    Task<List<WalletTransfer>> GetByWalletIdAsync(
        Guid walletId);
}