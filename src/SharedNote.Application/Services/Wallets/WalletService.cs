using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Constants;
using SharedNote.Application.DTOs.Wallets;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Wallets;

public sealed class WalletService : IWalletService
{
    private readonly IWalletRepository _walletRepository;
    private readonly IWalletMemberRepository _memberRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IWalletAccessService _walletAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IWalletAuditLogService _auditLogService;

    public WalletService(
        IWalletRepository walletRepository,
        IWalletMemberRepository memberRepository,
        ICurrentUserService currentUserService,
        IWalletAccessService walletAccessService,
        IUnitOfWork unitOfWork,
        IWalletAuditLogService auditLogService)
    {
        _walletRepository = walletRepository;
        _memberRepository = memberRepository;
        _currentUserService = currentUserService;
        _walletAccessService = walletAccessService;
        _unitOfWork = unitOfWork;
        _auditLogService = auditLogService;
    }

    public async Task<WalletResponse> CreateAsync(
        CreateWalletRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            var wallet = new Wallet(
                userId,
                request.Name.Trim(),
                request.Type.Trim(),
                request.Currency.Trim().ToUpperInvariant(),
                request.InitialBalance,
                request.AllowNegativeBalance,
                NormalizeNullable(request.Description),
                request.MonthlyBudget);

            await _walletRepository.AddAsync(
                wallet,
                cancellationToken);

            var ownerMember = new WalletMember(
                wallet.Id,
                userId,
                WalletMemberRole.Owner);

            await _memberRepository.AddAsync(
                ownerMember,
                cancellationToken);

            await _auditLogService.LogAsync(
                wallet.Id,
                WalletAuditActions.CreateWallet,
                WalletAuditEntityTypes.Wallet,
                wallet.Id,
                null,
                new
                {
                    wallet.Id,
                    wallet.OwnerId,
                    wallet.Name,
                    wallet.Type,
                    wallet.Currency,
                    wallet.InitialBalance,
                    wallet.CurrentBalance,
                    wallet.AllowNegativeBalance,
                    wallet.MonthlyBudget,
                    wallet.Description,
                    wallet.IsActive
                });

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            await dbTransaction.CommitAsync();

            return MapToResponse(wallet);
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<WalletResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var wallets =
            await _walletRepository.GetAccessibleAsync(
                userId,
                cancellationToken);

        var result = new List<WalletResponse>();

        foreach (var wallet in wallets)
        {
            if (!wallet.IsActive)
            {
                continue;
            }

            var role = wallet.OwnerId == userId
                ? WalletMemberRole.Owner
                : (await _memberRepository.GetAsync(
                    wallet.Id,
                    userId,
                    cancellationToken))?.Role;

            // GetAccessibleAsync already filters this, but keep the guard here
            // so a stale/inactive member row can never be shown as an owner.
            if (!role.HasValue)
            {
                continue;
            }

            result.Add(
                MapToResponse(wallet, role.Value));
        }

        return result;
    }

    public async Task<WalletResponse> GetByIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        var role =
            await _walletAccessService.GetRoleAsync(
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

        return MapToResponse(wallet, role);
    }

    public async Task<WalletResponse> UpdateAsync(
        Guid walletId,
        UpdateWalletRequest request,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            var wallet =
                await _walletRepository.GetByIdForUpdateAsync(
                    walletId);

            if (wallet is null ||
                !wallet.IsActive)
            {
                throw new NotFoundException(
                    "Wallet was not found.");
            }

            var oldValue = new
            {
                wallet.Id,
                wallet.OwnerId,
                wallet.Name,
                wallet.Type,
                wallet.Currency,
                wallet.InitialBalance,
                wallet.CurrentBalance,
                wallet.AllowNegativeBalance,
                wallet.MonthlyBudget,
                wallet.Description,
                wallet.IsActive
            };

            wallet.Update(
                request.Name.Trim(),
                request.Type.Trim(),
                request.Currency.Trim().ToUpperInvariant(),
                request.AllowNegativeBalance,
                NormalizeNullable(request.Description),
                request.MonthlyBudget);

            var newValue = new
            {
                wallet.Id,
                wallet.OwnerId,
                wallet.Name,
                wallet.Type,
                wallet.Currency,
                wallet.InitialBalance,
                wallet.CurrentBalance,
                wallet.AllowNegativeBalance,
                    wallet.MonthlyBudget,
                wallet.Description,
                wallet.IsActive
            };

            await _auditLogService.LogAsync(
                wallet.Id,
                WalletAuditActions.UpdateWallet,
                WalletAuditEntityTypes.Wallet,
                wallet.Id,
                oldValue,
                newValue);

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            await dbTransaction.CommitAsync();

            return MapToResponse(wallet);
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        var existingWallet =
            await _walletRepository.GetByIdAsync(
                walletId,
                cancellationToken);

        if (existingWallet is null ||
            !existingWallet.IsActive)
        {
            return;
        }

        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            var wallet =
                await _walletRepository.GetByIdForUpdateAsync(
                    walletId);

            if (wallet is null ||
                !wallet.IsActive)
            {
                throw new NotFoundException(
                    "Wallet was not found.");
            }

            var oldValue = new
            {
                wallet.Id,
                wallet.IsActive
            };

            wallet.Deactivate();

            var newValue = new
            {
                wallet.Id,
                wallet.IsActive
            };

            await _auditLogService.LogAsync(
                wallet.Id,
                WalletAuditActions.DeleteWallet,
                WalletAuditEntityTypes.Wallet,
                wallet.Id,
                oldValue,
                newValue);

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            await dbTransaction.CommitAsync();
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }
    }

    public async Task HideSharedAsync(Guid walletId, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var member = await _memberRepository.GetAsync(walletId, userId, cancellationToken);
        if (member is null)
            throw new NotFoundException("Ví chia sẻ không tồn tại trong danh sách của bạn.");
        _memberRepository.Remove(member);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private Guid GetCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedException(
                "Authentication is required.");
        }

        var userId = _currentUserService.UserId;

        if (!userId.HasValue)
        {
            throw new UnauthorizedException(
                "Authentication is invalid.");
        }

        return userId.Value;
    }

    private static string? NormalizeNullable(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static WalletResponse MapToResponse(
        Wallet wallet,
        WalletMemberRole? role = null)
    {
        return new WalletResponse
        {
            Id = wallet.Id,
            OwnerId = wallet.OwnerId,
            Role = role ?? WalletMemberRole.Owner,
            CanManage = role is null || role == WalletMemberRole.Owner,
            Name = wallet.Name,
            Type = wallet.Type,
            Currency = wallet.Currency,
            InitialBalance = wallet.InitialBalance,
            CurrentBalance = wallet.CurrentBalance,
            AllowNegativeBalance =
                wallet.AllowNegativeBalance,
            MonthlyBudget = wallet.MonthlyBudget,
            Description = wallet.Description,
            IsActive = wallet.IsActive,
            CreatedAt = wallet.CreatedAt,
            UpdatedAt = wallet.UpdatedAt
        };
    }
}
