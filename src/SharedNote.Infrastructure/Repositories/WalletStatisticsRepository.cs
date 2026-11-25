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
            var fromUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
            query = query.Where(
                x => x.TransactionDate >= fromUtc);
        }

        if (toDate.HasValue)
        {
            var toUtcExclusive = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(
                x => x.TransactionDate < toUtcExclusive);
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

        var monthly = await query
            .GroupBy(x => new { x.TransactionDate.Year, x.TransactionDate.Month })
            .Select(g => new MonthlyWalletStatisticsData
            {
                Month = $"{g.Key.Year:D4}-{g.Key.Month:D2}",
                Income = g.Where(x => x.Type == WalletTransactionType.Income).Sum(x => (decimal?)x.Amount) ?? 0,
                Expense = g.Where(x => x.Type == WalletTransactionType.Expense).Sum(x => (decimal?)x.Amount) ?? 0
            })
            .OrderBy(x => x.Month)
            .ToListAsync();

        return new WalletStatisticsData
        {
            TotalIncome = totalIncome,

            TotalExpense = totalExpense,

            TransactionCount = transactionCount,
            Monthly = monthly
        };
    }
}
