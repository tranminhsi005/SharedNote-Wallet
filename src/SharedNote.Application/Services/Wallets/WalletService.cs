using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Wallets;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Services.Wallets;

public sealed class WalletService
    : IWalletService
{
    private readonly IWalletRepository _walletRepository;
    private readonly IWalletMemberRepository _memberRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IWalletAccessService _walletAccessService;
    private readonly IUnitOfWork _unitOfWork;

    public WalletService(
        IWalletRepository walletRepository,
        IWalletMemberRepository memberRepository,
        ICurrentUserService currentUserService,
        IWalletAccessService walletAccessService,
        IUnitOfWork unitOfWork)
    {
        _walletRepository = walletRepository;
        _memberRepository = memberRepository;
        _currentUserService = currentUserService;
        _walletAccessService = walletAccessService;
        _unitOfWork = unitOfWork;
    }

    public async Task<WalletResponse> CreateAsync(
        CreateWalletRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var wallet = new Wallet(
            userId,
            request.Name.Trim(),
            request.Type.Trim(),
            request.Currency.Trim().ToUpperInvariant(),
            request.InitialBalance,
            request.AllowNegativeBalance,
            NormalizeNullable(request.Description));

        await _walletRepository.AddAsync(
            wallet,
            cancellationToken);

        var ownerMember =
            new WalletMember(
                wallet.Id,
                userId,
                Domain.Enums.WalletMemberRole.Owner);

        await _memberRepository.AddAsync(
            ownerMember,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(wallet);
    }

    public async Task<List<WalletResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var wallets =
            await _walletRepository.GetAccessibleAsync(
                userId,
                cancellationToken);

        var result =
            new List<WalletResponse>();

        foreach (var wallet in wallets)
        {
            result.Add(
                MapToResponse(wallet));
        }

        return result;
    }

    public async Task<WalletResponse> GetByIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureReadAsync(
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

        return MapToResponse(wallet);
    }

    public async Task<WalletResponse> UpdateAsync(
        Guid walletId,
        UpdateWalletRequest request,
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

        wallet.Update(
            request.Name.Trim(),
            request.Type.Trim(),
            request.Currency.Trim().ToUpperInvariant(),
            request.AllowNegativeBalance,
            NormalizeNullable(request.Description));

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(wallet);
    }

    public async Task DeleteAsync(
        Guid walletId,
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

        wallet.Deactivate();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private Guid GetCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedException(
                "Authentication is required.");
        }

        var userId =
            _currentUserService.UserId;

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
        Wallet wallet)
    {
        return new WalletResponse
        {
            Id = wallet.Id,
            OwnerId = wallet.OwnerId,
            Name = wallet.Name,
            Type = wallet.Type,
            Currency = wallet.Currency,
            InitialBalance = wallet.InitialBalance,
            CurrentBalance = wallet.CurrentBalance,
            AllowNegativeBalance =
                wallet.AllowNegativeBalance,
            Description = wallet.Description,
            IsActive = wallet.IsActive,
            CreatedAt = wallet.CreatedAt,
            UpdatedAt = wallet.UpdatedAt
        };
    }
}