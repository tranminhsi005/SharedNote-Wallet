using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Wallets.Statistics;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.Application.Services.Wallets;

public class WalletStatisticsService
    : IWalletStatisticsService
{
    private readonly IWalletRepository _walletRepository;
    private readonly IWalletAccessService _walletAccessService;
    private readonly IWalletStatisticsRepository
        _walletStatisticsRepository;

    public WalletStatisticsService(
        IWalletRepository walletRepository,
        IWalletAccessService walletAccessService,
        IWalletStatisticsRepository walletStatisticsRepository)
    {
        _walletRepository = walletRepository;
        _walletAccessService = walletAccessService;
        _walletStatisticsRepository =
            walletStatisticsRepository;
    }

    public async Task<WalletStatisticsResponse>
        GetStatisticsAsync(
            Guid walletId,
            GetWalletStatisticsRequest request)
    {
        var wallet =
            await GetAccessibleWalletAsync(walletId);

        var data =
            await _walletStatisticsRepository
                .GetStatisticsAsync(
                    walletId,
                    request.FromDate,
                    request.ToDate);

        return MapStatistics(
            wallet.CurrentBalance,
            data);
    }

    public async Task<WalletDashboardResponse>
        GetDashboardAsync(
            Guid walletId,
            GetWalletStatisticsRequest request)
    {
        var wallet =
            await GetAccessibleWalletAsync(walletId);

        var data =
            await _walletStatisticsRepository
                .GetStatisticsAsync(
                    walletId,
                    request.FromDate,
                    request.ToDate);

        return new WalletDashboardResponse
        {
            WalletId = wallet.Id,

            WalletName = wallet.Name,

            Currency = wallet.Currency,

            Statistics = MapStatistics(
                wallet.CurrentBalance,
                data)
        };
    }

    private async Task<
        SharedNote.Domain.Entities.Wallet>
        GetAccessibleWalletAsync(
            Guid walletId)
    {
        await _walletAccessService
            .EnsureReadAsync(walletId);

        var wallet =
            await _walletRepository
                .GetByIdAsync(walletId);

        if (wallet == null || !wallet.IsActive)
        {
            throw new NotFoundException(
                "Wallet not found.");
        }

        return wallet;
    }

    private WalletStatisticsResponse MapStatistics(
        decimal currentBalance,
        Common.Models.Wallets.WalletStatisticsData data)
    {
        return new WalletStatisticsResponse
        {
            CurrentBalance = currentBalance,

            TotalIncome = data.TotalIncome,

            TotalExpense = data.TotalExpense,

            TransactionCount = data.TransactionCount,
            Monthly = data.Monthly.Select(x => new MonthlyWalletStatisticsResponse
            {
                Month = x.Month,
                Income = x.Income,
                Expense = x.Expense
            }).ToList()
        };
    }
}
