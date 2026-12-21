using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Common.Helpers;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Authorization.Wallets;

public sealed class WalletAccessService
    : IWalletAccessService
{
    private readonly IWalletRepository _walletRepository;
    private readonly IWalletMemberRepository _memberRepository;
    private readonly ICurrentUserService _currentUserService;

    public WalletAccessService(
        IWalletRepository walletRepository,
        IWalletMemberRepository memberRepository,
        ICurrentUserService currentUserService)
    {
        _walletRepository = walletRepository;
        _memberRepository = memberRepository;
        _currentUserService = currentUserService;
    }

    public async Task<WalletMemberRole> GetRoleAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.GetRequiredUserId();

        var wallet =
            await _walletRepository.GetByIdAsync(
                walletId,
                cancellationToken);

        if (wallet is null ||
            !wallet.IsActive)
        {
            throw new NotFoundException(
                "Wallet was not found.");
        }

        if (wallet.OwnerId == userId)
        {
            return WalletMemberRole.Owner;
        }

        var member =
            await _memberRepository.GetAsync(
                walletId,
                userId,
                cancellationToken);

        if (member is null ||
            !member.IsActive)
        {
            throw new NotFoundException(
                "Wallet was not found.");
        }

        return member.Role;
    }

    public async Task EnsureReadAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        await GetRoleAsync(
            walletId,
            cancellationToken);
    }

    public async Task EnsureEditAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        var role =
            await GetRoleAsync(
                walletId,
                cancellationToken);

        if (role != WalletMemberRole.Owner &&
            role != WalletMemberRole.Editor)
        {
            throw new ForbiddenException(
                "You do not have permission to edit this wallet.");
        }
    }

    public async Task EnsureManageAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        var role =
            await GetRoleAsync(
                walletId,
                cancellationToken);

        if (role != WalletMemberRole.Owner)
        {
            throw new ForbiddenException(
                "You do not have permission to manage this wallet.");
        }
    }
}