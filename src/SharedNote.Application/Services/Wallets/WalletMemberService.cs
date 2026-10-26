using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Wallets;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Wallets;

public sealed class WalletMemberService
    : IWalletMemberService
{
    private readonly IWalletMemberRepository _memberRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IUserRepository _userRepository;
    private readonly IWalletAccessService _walletAccessService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public WalletMemberService(
        IWalletMemberRepository memberRepository,
        IWalletRepository walletRepository,
        IUserRepository userRepository,
        IWalletAccessService walletAccessService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _memberRepository = memberRepository;
        _walletRepository = walletRepository;
        _userRepository = userRepository;
        _walletAccessService = walletAccessService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<List<WalletMemberResponse>> GetAllAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureReadAsync(
            walletId,
            cancellationToken);

        var members =
            await _memberRepository.GetByWalletIdAsync(
                walletId,
                cancellationToken);

        var result =
            new List<WalletMemberResponse>();

        foreach (var member in members)
        {
            var user =
                await _userRepository.GetByIdAsync(
                    member.UserId,
                    cancellationToken);

            if (user is null)
            {
                continue;
            }

            result.Add(
                MapToResponse(
                    member,
                    user));
        }

        return result;
    }

    public async Task<WalletMemberResponse> AddAsync(
        Guid walletId,
        AddWalletMemberRequest request,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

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

        var user =
            await _userRepository.GetByUsernameOrEmailAsync(
                request.UsernameOrEmail.Trim(),
                cancellationToken);

        if (user is null ||
            !user.IsActive)
        {
            throw new NotFoundException(
                "User was not found.");
        }

        var existingMember =
            await _memberRepository.GetAsync(
                walletId,
                user.Id,
                cancellationToken);

        if (existingMember is not null && existingMember.IsActive)
        {
            throw new ConflictException(
                "User is already a member of this wallet.");
        }

        // Removing a share deactivates the existing row. Reactivate that row
        // when the owner shares the wallet again instead of inserting a
        // duplicate WalletId/UserId pair.
        if (existingMember is not null)
        {
            existingMember.ChangeRole(request.Role);
            existingMember.Activate();

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToResponse(existingMember, user);
        }

        var member =
            new WalletMember(
                walletId,
                user.Id,
                request.Role);

        await _memberRepository.AddAsync(
            member,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(
            member,
            user);
    }

    public async Task<WalletMemberResponse> UpdateRoleAsync(
        Guid walletId,
        Guid userId,
        UpdateWalletMemberRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

        if (request.Role ==
            WalletMemberRole.Owner)
        {
            throw new ConflictException(
                "Owner role cannot be assigned through this endpoint.");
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
                "Wallet member was not found.");
        }

        if (member.Role ==
            WalletMemberRole.Owner)
        {
            throw new ConflictException(
                "The wallet owner role cannot be changed.");
        }

        member.ChangeRole(
            request.Role);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var user =
            await _userRepository.GetByIdAsync(
                userId,
                cancellationToken);

        if (user is null)
        {
            throw new NotFoundException(
                "User was not found.");
        }

        return MapToResponse(
            member,
            user);
    }

    public async Task RemoveAsync(
        Guid walletId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

        var member =
            await _memberRepository.GetAsync(
                walletId,
                userId,
                cancellationToken);

        if (member is null ||
            !member.IsActive)
        {
            throw new NotFoundException(
                "Wallet member was not found.");
        }

        if (member.Role ==
            WalletMemberRole.Owner)
        {
            throw new ConflictException(
                "The wallet owner cannot be removed.");
        }

        member.Deactivate();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private static WalletMemberResponse MapToResponse(
        WalletMember member,
        User user)
    {
        return new WalletMemberResponse
        {
            UserId = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Role = member.Role,
            JoinedAt = member.JoinedAt,
            IsActive = member.IsActive
        };
    }
}
