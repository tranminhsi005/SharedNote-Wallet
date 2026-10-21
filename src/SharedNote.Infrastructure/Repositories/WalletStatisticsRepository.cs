using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Common.Models.Wallets;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Enums;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public class WalletStatisticsRepository
    : IWalletStatisticsRepository
{
    private readonly AppDbContext _context;

    public WalletStatisticsRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public async Task<WalletStatisticsData> GetStatisticsAsync(
        Guid walletId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var query = _context.WalletTransactions
            .AsNoTracking()
            .Where(x => x.WalletId == walletId);

        if (fromDate.HasValue)
        {
            query = query.Where(
                x => x.TransactionDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(
                x => x.TransactionDate <= toDate.Value);
        }

        decimal totalIncome =
            await query
                .Where(x =>
                    x.Type == WalletTransactionType.Income)
                .SumAsync(x => x.Amount);

        decimal totalExpense =
            await query
                .Where(x =>
                    x.Type == WalletTransactionType.Expense)
                .SumAsync(x => x.Amount);

        int transactionCount =
            await query.CountAsync();

        return new WalletStatisticsData
        {
            TotalIncome = totalIncome,

            TotalExpense = totalExpense,

            TransactionCount = transactionCount
        };
    }
}
