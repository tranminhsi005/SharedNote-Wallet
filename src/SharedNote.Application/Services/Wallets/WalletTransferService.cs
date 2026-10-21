using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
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
        await _walletAccessService.EnsureEditAsync(
            request.FromWalletId);

        await _walletAccessService.EnsureEditAsync(
            request.ToWalletId);

        var userId = GetCurrentUserId();

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Wallet firstWallet;
            Wallet secondWallet;

            /*
             * Luôn load wallet theo thứ tự Guid cố định.
             *
             * Mục đích:
             * A -> B và B -> A
             * không lock ngược thứ tự.
             *
             * Giảm nguy cơ deadlock khi có
             * nhiều transfer đồng thời.
             */
            if (request.FromWalletId.CompareTo(
                    request.ToWalletId) < 0)
            {
                firstWallet =
                    await _walletRepository.GetByIdForUpdateAsync(
                        request.FromWalletId)
                    ?? throw new NotFoundException(
                        "Source wallet not found.");

                secondWallet =
                    await _walletRepository.GetByIdForUpdateAsync(
                        request.ToWalletId)
                    ?? throw new NotFoundException(
                        "Destination wallet not found.");
            }
            else
            {
                firstWallet =
                    await _walletRepository.GetByIdForUpdateAsync(
                        request.ToWalletId)
                    ?? throw new NotFoundException(
                        "Destination wallet not found.");

                secondWallet =
                    await _walletRepository.GetByIdForUpdateAsync(
                        request.FromWalletId)
                    ?? throw new NotFoundException(
                        "Source wallet not found.");
            }

            Wallet sourceWallet;
            Wallet destinationWallet;

            if (firstWallet.Id ==
                request.FromWalletId)
            {
                sourceWallet = firstWallet;
                destinationWallet = secondWallet;
            }
            else
            {
                sourceWallet = secondWallet;
                destinationWallet = firstWallet;
            }

            if (!sourceWallet.IsActive)
            {
                throw new NotFoundException(
                    "Source wallet not found.");
            }

            if (!destinationWallet.IsActive)
            {
                throw new NotFoundException(
                    "Destination wallet not found.");
            }

            if (sourceWallet.Currency !=
                destinationWallet.Currency)
            {
                throw new ConflictException(
                    "Source and destination wallet must use the same currency.");
            }

            if (!sourceWallet.AllowNegativeBalance
                && sourceWallet.CurrentBalance <
                   request.Amount)
            {
                throw new ConflictException(
                    "Insufficient source wallet balance.");
            }

            var transfer = new WalletTransfer(
                sourceWallet.Id,
                destinationWallet.Id,
                userId,
                request.Amount,
                NormalizeNullable(request.Description),
                request.TransferDate);

            /*
             * Trừ source.
             */
            sourceWallet.ApplyTransferOut(
                request.Amount);

            /*
             * Cộng destination.
             */
            destinationWallet.ApplyTransferIn(
                request.Amount);

            await _walletTransferRepository.AddAsync(
                transfer);

            /*
             * Audit cho source wallet.
             */
            await _auditLogService.LogAsync(
                sourceWallet.Id,
                WalletAuditActions.CreateTransfer,
                WalletAuditEntityTypes.WalletTransfer,
                transfer.Id,
                null,
                new
                {
                    transfer.Id,
                    transfer.FromWalletId,
                    transfer.ToWalletId,
                    transfer.CreatedByUserId,
                    transfer.Amount,
                    transfer.Description,
                    transfer.TransferDate,
                    Direction = "OUT"
                });

            /*
             * Audit thêm cho destination wallet.
             *
             * Vì WalletAuditLog chỉ có một WalletId,
             * nếu chỉ log source thì người quản lý destination
             * sẽ không thấy giao dịch transfer đi vào ví của họ.
             */
            await _auditLogService.LogAsync(
                destinationWallet.Id,
                WalletAuditActions.CreateTransfer,
                WalletAuditEntityTypes.WalletTransfer,
                transfer.Id,
                null,
                new
                {
                    transfer.Id,
                    transfer.FromWalletId,
                    transfer.ToWalletId,
                    transfer.CreatedByUserId,
                    transfer.Amount,
                    transfer.Description,
                    transfer.TransferDate,
                    Direction = "IN"
                });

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

    public async Task<List<WalletTransferResponse>> GetByWalletIdAsync(
        Guid walletId)
    {
        await _walletAccessService.EnsureReadAsync(
            walletId);

        var wallet =
            await _walletRepository.GetByIdAsync(
                walletId);

        if (wallet == null ||
            !wallet.IsActive)
        {
            throw new NotFoundException(
                "Wallet not found.");
        }

        var transfers =
            await _walletTransferRepository
                .GetByWalletIdAsync(walletId);

        var result =
            new List<WalletTransferResponse>();

        foreach (var transfer in transfers)
        {
            result.Add(
                    await MapToResponseAsync(transfer));
        }

        return result;
    }

    public async Task<WalletTransferResponse> GetByIdAsync(
        Guid transferId)
    {
        var transfer =
            await _walletTransferRepository
                .GetByIdAsync(transferId);

        if (transfer == null)
        {
            throw new NotFoundException(
                "Transfer not found.");
        }

        var fromRole =
            await _walletAccessService
                .GetRoleAsync(
                    transfer.FromWalletId);

        if (fromRole == null)
        {
            var toRole =
                await _walletAccessService
                    .GetRoleAsync(
                        transfer.ToWalletId);

            if (toRole == null)
            {
                throw new ForbiddenException(
                    "You do not have access to this transfer.");
            }
        }

        return await MapToResponseAsync(transfer);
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

    private async Task<WalletTransferResponse> MapToResponseAsync(
        WalletTransfer transfer)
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
            CreatedByUserId =
                transfer.CreatedByUserId,
            CreatedByName = user?.FullName ?? user?.Username,
            Amount = transfer.Amount,
            Description = transfer.Description,
            TransferDate =
                transfer.TransferDate,
            CreatedAt =
                transfer.CreatedAt
        };
    }
}
