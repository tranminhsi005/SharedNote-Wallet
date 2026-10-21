using SharedNote.Application.DTOs.Wallets.Transfers;

namespace SharedNote.Application.Interfaces.Services;

public interface IWalletTransferService
{
    Task<WalletTransferResponse> CreateAsync(
        CreateWalletTransferRequest request);

    Task<List<WalletTransferResponse>> GetByWalletIdAsync(
        Guid walletId);

    Task<WalletTransferResponse> GetByIdAsync(
        Guid transferId);
}