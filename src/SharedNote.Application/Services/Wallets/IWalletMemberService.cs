using SharedNote.Application.DTOs.Wallets;

namespace SharedNote.Application.Services.Wallets;

public interface IWalletMemberService
{
    Task<List<WalletMemberResponse>> GetAllAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task<WalletMemberResponse> AddAsync(
        Guid walletId,
        AddWalletMemberRequest request,
        CancellationToken cancellationToken = default);

    Task<WalletMemberResponse> UpdateRoleAsync(
        Guid walletId,
        Guid userId,
        UpdateWalletMemberRoleRequest request,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        Guid walletId,
        Guid userId,
        CancellationToken cancellationToken = default);
}