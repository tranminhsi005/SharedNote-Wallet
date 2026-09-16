using SharedNote.Domain.Enums;

namespace SharedNote.Application.Authorization.Wallets;

public interface IWalletAccessService
{
    Task<WalletMemberRole> GetRoleAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task EnsureReadAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task EnsureEditAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task EnsureManageAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);
}