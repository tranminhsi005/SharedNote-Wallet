using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Constants;
using SharedNote.Application.DTOs.Wallets.Transactions;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;
using System.Text;
using SharedNote.Application.Services.Notifications;

namespace SharedNote.Application.Services.Wallets;

public class WalletTransactionService : IWalletTransactionService
{
    private readonly IWalletRepository _walletRepository;
    private readonly IWalletTransactionRepository _walletTransactionRepository;
    private readonly IWalletAccessService _walletAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IWalletAuditLogService _auditLogService;
    private readonly INotificationWriter _notificationWriter;

    public WalletTransactionService(
        IWalletRepository walletRepository,
        IWalletTransactionRepository walletTransactionRepository,
        IWalletAccessService walletAccessService,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        IWalletAuditLogService auditLogService,
        IUserRepository userRepository,
        INotificationWriter notificationWriter)
    {
        _walletRepository = walletRepository;
        _walletTransactionRepository = walletTransactionRepository;
        _walletAccessService = walletAccessService;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
        _userRepository = userRepository;
        _notificationWriter = notificationWriter;
    }

    public async Task<WalletTransactionResponse> CreateAsync(
        Guid walletId,
        CreateWalletTransactionRequest request)
    {
        await _walletAccessService.EnsureEditAsync(
            walletId);

        var userId = GetCurrentUserId();

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            var wallet =
                await _walletRepository.GetByIdForUpdateAsync(
                    walletId);

            if (wallet == null ||
                !wallet.IsActive)
            {
                throw new NotFoundException(
                    "Wallet not found.");
            }

            if (request.Type == WalletTransactionType.Expense
                && !wallet.AllowNegativeBalance
                && wallet.CurrentBalance < request.Amount)
            {
                throw new ConflictException(
                    "Insufficient wallet balance.");
            }

            var transaction = new WalletTransaction(
                walletId,
                userId,
                request.Type,
                request.Amount,
                NormalizeNullable(request.Description),
                request.TransactionDate);

            if (request.Type ==
                WalletTransactionType.Income)
            {
                wallet.ApplyIncome(
                    request.Amount);
            }
            else
            {
                wallet.ApplyExpense(
                    request.Amount);
            }

            await _walletTransactionRepository.AddAsync(
                transaction);

            await _auditLogService.LogAsync(
                wallet.Id,
                WalletAuditActions.CreateTransaction,
                WalletAuditEntityTypes.WalletTransaction,
                transaction.Id,
                null,
                new
                {
                    transaction.Id,
                    transaction.WalletId,
                    transaction.CreatedByUserId,
                    Type = transaction.Type.ToString(),
                    transaction.Amount,
                    transaction.Description,
                    transaction.TransactionDate
                });

            await _unitOfWork.SaveChangesAsync();

            if (wallet.MonthlyBudget.HasValue && request.Type == WalletTransactionType.Expense)
            {
                var firstDay = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var totalExpense = await _walletTransactionRepository.GetExpenseTotalAsync(wallet.Id, firstDay, DateTime.UtcNow);
                var ratio = totalExpense / wallet.MonthlyBudget.Value;
                if (ratio >= 1m || ratio >= .8m)
                {
                    var type = ratio >= 1m ? NotificationType.BudgetExceeded : NotificationType.BudgetWarning;
                    var title = ratio >= 1m ? "Đã vượt ngân sách" : "Sắp vượt ngân sách";
                    await _notificationWriter.NotifyAsync(wallet.OwnerId, type, title,
                        $"Ví {wallet.Name} đã sử dụng {totalExpense:N0}/{wallet.MonthlyBudget.Value:N0} {wallet.Currency} ngân sách tháng này.");
                    await _unitOfWork.SaveChangesAsync();
                }
            }

            await dbTransaction.CommitAsync();

            return await MapToResponseAsync(transaction);
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }
    }

    public async Task<WalletTransactionPagedResponse> GetAllAsync(
        Guid walletId,
        GetWalletTransactionsRequest request)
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

        var result =
            await _walletTransactionRepository.GetPagedAsync(
                walletId,
                request);

        var responseItems =
            new List<WalletTransactionResponse>();

        foreach (var transaction in result.Items)
        {
            responseItems.Add(
                await MapToResponseAsync(transaction));
        }

        var totalPages = 0;

        if (result.TotalItems > 0)
        {
            totalPages =
                (result.TotalItems +
                 request.PageSize - 1)
                / request.PageSize;
        }

        return new WalletTransactionPagedResponse
        {
            Items = responseItems,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalItems = result.TotalItems,
            TotalPages = totalPages
        };
    }

    public async Task<byte[]> ExportCsvAsync(Guid walletId, GetWalletTransactionsRequest request)
    {
        var exportRequest = new GetWalletTransactionsRequest
        {
            Page = 1,
            PageSize = 100000,
            Type = request.Type,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            MinAmount = request.MinAmount,
            MaxAmount = request.MaxAmount,
            Keyword = request.Keyword,
            SortBy = request.SortBy,
            SortDirection = request.SortDirection
        };
        var result = await GetAllAsync(walletId, exportRequest);
        var csv = new StringBuilder("Nội dung,Loại,Số tiền,Ngày giao dịch,Người thực hiện\r\n");
        foreach (var item in result.Items)
        {
            var description = (item.Description ?? "Giao dịch").Replace("\"", "\"\"");
            csv.Append('"').Append(description).Append("\",")
                .Append(item.Type == WalletTransactionType.Income ? "Thu" : "Chi").Append(',')
                .Append(item.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                .Append(item.TransactionDate.ToString("O")).Append(',')
                .Append('"').Append((item.CreatedByName ?? "").Replace("\"", "\"\"")).Append("\"\r\n");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }

    public async Task<WalletTransactionResponse> GetByIdAsync(
        Guid walletId,
        Guid transactionId)
    {
        await _walletAccessService.EnsureReadAsync(
            walletId);

        var transaction =
            await _walletTransactionRepository
                .GetByIdAsync(transactionId);

        if (transaction == null ||
            transaction.WalletId != walletId)
        {
            throw new NotFoundException(
                "Transaction not found.");
        }

        return await MapToResponseAsync(transaction);
    }

    public async Task<WalletTransactionResponse> UpdateAsync(
        Guid walletId,
        Guid transactionId,
        UpdateWalletTransactionRequest request)
    {
        await _walletAccessService.EnsureEditAsync(
            walletId);

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            var wallet =
                await _walletRepository.GetByIdForUpdateAsync(
                    walletId);

            if (wallet == null ||
                !wallet.IsActive)
            {
                throw new NotFoundException(
                    "Wallet not found.");
            }

            var transaction =
                await _walletTransactionRepository
                    .GetByIdForUpdateAsync(
                        transactionId);

            if (transaction == null ||
                transaction.WalletId != walletId)
            {
                throw new NotFoundException(
                    "Transaction not found.");
            }

            var oldValue = new
            {
                transaction.Id,
                transaction.WalletId,
                transaction.CreatedByUserId,
                Type = transaction.Type.ToString(),
                transaction.Amount,
                transaction.Description,
                transaction.TransactionDate
            };

            /*
             * Bước 1:
             * Hoàn tác ảnh hưởng của transaction cũ.
             */
            if (transaction.Type ==
                WalletTransactionType.Income)
            {
                wallet.ReverseIncome(
                    transaction.Amount);
            }
            else
            {
                wallet.ReverseExpense(
                    transaction.Amount);
            }

            /*
             * Bước 2:
             * Kiểm tra transaction mới.
             */
            if (request.Type ==
                    WalletTransactionType.Expense
                && !wallet.AllowNegativeBalance
                && wallet.CurrentBalance < request.Amount)
            {
                throw new ConflictException(
                    "Insufficient wallet balance.");
            }

            /*
             * Bước 3:
             * Áp dụng transaction mới.
             */
            if (request.Type ==
                WalletTransactionType.Income)
            {
                wallet.ApplyIncome(
                    request.Amount);
            }
            else
            {
                wallet.ApplyExpense(
                    request.Amount);
            }

            /*
             * Bước 4:
             * Update entity.
             */
            transaction.Update(
                request.Type,
                request.Amount,
                NormalizeNullable(request.Description),
                request.TransactionDate);

            var newValue = new
            {
                transaction.Id,
                transaction.WalletId,
                transaction.CreatedByUserId,
                Type = transaction.Type.ToString(),
                transaction.Amount,
                transaction.Description,
                transaction.TransactionDate
            };

            await _auditLogService.LogAsync(
                wallet.Id,
                WalletAuditActions.UpdateTransaction,
                WalletAuditEntityTypes.WalletTransaction,
                transaction.Id,
                oldValue,
                newValue);

            await _unitOfWork.SaveChangesAsync();

            await dbTransaction.CommitAsync();

            return await MapToResponseAsync(transaction);
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(
        Guid walletId,
        Guid transactionId)
    {
        await _walletAccessService.EnsureEditAsync(
            walletId);

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            var wallet =
                await _walletRepository.GetByIdForUpdateAsync(
                    walletId);

            if (wallet == null ||
                !wallet.IsActive)
            {
                throw new NotFoundException(
                    "Wallet not found.");
            }

            var transaction =
                await _walletTransactionRepository
                    .GetByIdForUpdateAsync(
                        transactionId);

            if (transaction == null ||
                transaction.WalletId != walletId)
            {
                throw new NotFoundException(
                    "Transaction not found.");
            }

            var oldValue = new
            {
                transaction.Id,
                transaction.WalletId,
                transaction.CreatedByUserId,
                Type = transaction.Type.ToString(),
                transaction.Amount,
                transaction.Description,
                transaction.TransactionDate
            };

            if (transaction.Type ==
                WalletTransactionType.Income)
            {
                wallet.ReverseIncome(
                    transaction.Amount);
            }
            else
            {
                wallet.ReverseExpense(
                    transaction.Amount);
            }

            _walletTransactionRepository.Remove(
                transaction);

            await _auditLogService.LogAsync(
                wallet.Id,
                WalletAuditActions.DeleteTransaction,
                WalletAuditEntityTypes.WalletTransaction,
                transaction.Id,
                oldValue,
                null);

            await _unitOfWork.SaveChangesAsync();

            await dbTransaction.CommitAsync();
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }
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

    private async Task<WalletTransactionResponse> MapToResponseAsync(
        WalletTransaction transaction)
    {
        var user = await _userRepository.GetByIdAsync(transaction.CreatedByUserId);

        return new WalletTransactionResponse
        {
            Id = transaction.Id,
            WalletId = transaction.WalletId,
            CreatedByUserId =
                transaction.CreatedByUserId,
            CreatedByName = user?.FullName ?? user?.Username,
            Type = transaction.Type,
            Amount = transaction.Amount,
            Description = transaction.Description,
            TransactionDate =
                transaction.TransactionDate,
            CreatedAt = transaction.CreatedAt,
            UpdatedAt = transaction.UpdatedAt
        };
    }
}
