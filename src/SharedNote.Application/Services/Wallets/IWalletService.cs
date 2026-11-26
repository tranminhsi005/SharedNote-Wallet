using SharedNote.Application.DTOs.Wallets;

namespace SharedNote.Application.Services.Wallets;

public interface IWalletService
{
    Task<WalletResponse> CreateAsync(
        CreateWalletRequest request,
        CancellationToken cancellationToken = default);

    Task<List<WalletResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<WalletResponse> GetByIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task<WalletResponse> UpdateAsync(
        Guid walletId,
        UpdateWalletRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task HideSharedAsync(Guid walletId, CancellationToken cancellationToken = default);
}
