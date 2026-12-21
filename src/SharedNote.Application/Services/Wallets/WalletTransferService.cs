using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Common.Helpers;
using SharedNote.Application.Constants;
using SharedNote.Application.DTOs.Wallets.Transfers;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Services.Wallets;

public class WalletTransferService : IWalletTransferService
{
    private readonly IWalletRepository _walletRepository;
    private readonly IWalletTransferRepository _walletTransferRepository;
    private readonly IWalletAccessService _walletAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IWalletAuditLogService _auditLogService;

    public WalletTransferService(
        IWalletRepository walletRepository,
        IWalletTransferRepository walletTransferRepository,
        IWalletAccessService walletAccessService,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        IWalletAuditLogService auditLogService,
        IUserRepository userRepository)
    {
        _walletRepository = walletRepository;
        _walletTransferRepository = walletTransferRepository;
        _walletAccessService = walletAccessService;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
        _userRepository = userRepository;
    }

    public async Task<WalletTransferResponse> CreateAsync(
        CreateWalletTransferRequest request)
    {
        await _walletAccessService.EnsureEditAsync(request.FromWalletId);
        await _walletAccessService.EnsureEditAsync(request.ToWalletId);

        var userId = _currentUserService.GetRequiredUserId();

        await using var dbTransaction = await _unitOfWork.BeginTransactionAsync();

        try
        {
            var (sourceWallet, destinationWallet) = await LoadAndLockWalletPairAsync(
                request.FromWalletId,
                request.ToWalletId);

            if (!sourceWallet.IsActive)
                throw new NotFoundException("Source wallet not found.");

            if (!destinationWallet.IsActive)
                throw new NotFoundException("Destination wallet not found.");

            if (sourceWallet.Currency != destinationWallet.Currency)
                throw new ConflictException("Source and destination wallet must use the same currency.");

            if (!sourceWallet.AllowNegativeBalance && sourceWallet.CurrentBalance < request.Amount)
                throw new ConflictException("Insufficient source wallet balance.");

            var transfer = new WalletTransfer(
                sourceWallet.Id,
                destinationWallet.Id,
                userId,
                request.Amount,
                InputNormalizer.NormalizeNullable(request.Description),
                request.TransferDate);

            sourceWallet.ApplyTransferOut(request.Amount);
            destinationWallet.ApplyTransferIn(request.Amount);

            await _walletTransferRepository.AddAsync(transfer);

            await _auditLogService.LogAsync(
                sourceWallet.Id,
                WalletAuditActions.CreateTransfer,
                WalletAuditEntityTypes.WalletTransfer,
                transfer.Id,
                null,
                BuildAuditSnapshot(transfer, "OUT"));

            // WalletAuditLog holds a single WalletId, so mirror the entry on the destination wallet for its managers.
            await _auditLogService.LogAsync(
                destinationWallet.Id,
                WalletAuditActions.CreateTransfer,
                WalletAuditEntityTypes.WalletTransfer,
                transfer.Id,
                null,
                BuildAuditSnapshot(transfer, "IN"));

            await _unitOfWork.SaveChangesAsync();
            await dbTransaction.CommitAsync();

            return await MapToResponseAsync(transfer);
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<WalletTransferResponse>> GetByWalletIdAsync(Guid walletId)
    {
        await _walletAccessService.EnsureReadAsync(walletId);

        var wallet = await _walletRepository.GetByIdAsync(walletId);
        if (wallet == null || !wallet.IsActive)
            throw new NotFoundException("Wallet not found.");

        var transfers = await _walletTransferRepository.GetByWalletIdAsync(walletId);

        var result = new List<WalletTransferResponse>();
        foreach (var transfer in transfers)
            result.Add(await MapToResponseAsync(transfer));

        return result;
    }

    public async Task<WalletTransferResponse> GetByIdAsync(Guid transferId)
    {
        var transfer = await _walletTransferRepository.GetByIdAsync(transferId);
        if (transfer == null)
            throw new NotFoundException("Transfer not found.");

        var fromRole = await _walletAccessService.GetRoleAsync(transfer.FromWalletId);
        if (fromRole == null)
        {
            var toRole = await _walletAccessService.GetRoleAsync(transfer.ToWalletId);
            if (toRole == null)
                throw new ForbiddenException("You do not have access to this transfer.");
        }

        return await MapToResponseAsync(transfer);
    }

    private async Task<(Wallet Source, Wallet Destination)> LoadAndLockWalletPairAsync(
        Guid fromWalletId,
        Guid toWalletId)
    {
        // Lock in canonical Guid order so A -> B and B -> A transfers do not deadlock.
        if (fromWalletId.CompareTo(toWalletId) < 0)
        {
            var source = await _walletRepository.GetByIdForUpdateAsync(fromWalletId)
                ?? throw new NotFoundException("Source wallet not found.");
            var destination = await _walletRepository.GetByIdForUpdateAsync(toWalletId)
                ?? throw new NotFoundException("Destination wallet not found.");
            return (source, destination);
        }

        var lockedDestination = await _walletRepository.GetByIdForUpdateAsync(toWalletId)
            ?? throw new NotFoundException("Destination wallet not found.");
        var lockedSource = await _walletRepository.GetByIdForUpdateAsync(fromWalletId)
            ?? throw new NotFoundException("Source wallet not found.");
        return (lockedSource, lockedDestination);
    }

    private static object BuildAuditSnapshot(WalletTransfer transfer, string direction) => new
    {
        transfer.Id,
        transfer.FromWalletId,
        transfer.ToWalletId,
        transfer.CreatedByUserId,
        transfer.Amount,
        transfer.Description,
        transfer.TransferDate,
        Direction = direction
    };

    private async Task<WalletTransferResponse> MapToResponseAsync(WalletTransfer transfer)
    {
        var fromWallet = await _walletRepository.GetByIdAsync(transfer.FromWalletId);
        var toWallet = await _walletRepository.GetByIdAsync(transfer.ToWalletId);
        var user = await _userRepository.GetByIdAsync(transfer.CreatedByUserId);

        return new WalletTransferResponse
        {
            Id = transfer.Id,
            FromWalletId = transfer.FromWalletId,
            ToWalletId = transfer.ToWalletId,
            FromWalletName = fromWallet?.Name,
            ToWalletName = toWallet?.Name,
            CreatedByUserId = transfer.CreatedByUserId,
            CreatedByName = user?.FullName ?? user?.Username,
            Amount = transfer.Amount,
            Description = transfer.Description,
            TransferDate = transfer.TransferDate,
            CreatedAt = transfer.CreatedAt
        };
    }
}
