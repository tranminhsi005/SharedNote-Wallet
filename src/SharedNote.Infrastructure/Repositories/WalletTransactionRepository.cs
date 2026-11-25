using Microsoft.EntityFrameworkCore;
using SharedNote.Application.DTOs.Wallets.Transactions;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public class WalletTransactionRepository
    : IWalletTransactionRepository
{
    private readonly AppDbContext _context;

    public WalletTransactionRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<decimal> GetExpenseTotalAsync(Guid walletId, DateTime fromDate, DateTime toDate)
    {
        return _context.WalletTransactions
            .Where(x => x.WalletId == walletId &&
                        x.Type == WalletTransactionType.Expense &&
                        x.TransactionDate >= fromDate &&
                        x.TransactionDate <= toDate)
            .SumAsync(x => (decimal?)x.Amount)!
            .ContinueWith(task => task.Result ?? 0m);
    }

    public async Task AddAsync(WalletTransaction transaction)
    {
        await _context.WalletTransactions
            .AddAsync(transaction);
    }

    public async Task<WalletTransaction?> GetByIdAsync(Guid id)
    {
        return await _context.WalletTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<WalletTransaction?> GetByIdForUpdateAsync(Guid id)
    {
        return await _context.WalletTransactions
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<WalletTransaction>>
        GetByWalletIdAsync(Guid walletId)
    {
        return await _context.WalletTransactions
            .AsNoTracking()
            .Where(x => x.WalletId == walletId)
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<(List<WalletTransaction> Items, int TotalItems)>
        GetPagedAsync(
            Guid walletId,
            GetWalletTransactionsRequest request)
    {
        var query = _context.WalletTransactions
            .AsNoTracking()
            .Where(x => x.WalletId == walletId);

        // Filter theo Type
        if (request.Type.HasValue)
        {
            query = query.Where(
                x => x.Type == request.Type.Value);
        }


        // Filter theo FromDate
        if (request.FromDate.HasValue)
        {
            query = query.Where(
                x => x.TransactionDate >=
                     request.FromDate.Value);
        }

        // Filter theo ToDate
        if (request.ToDate.HasValue)
        {
            query = query.Where(
                x => x.TransactionDate <=
                     request.ToDate.Value);
        }

        // Filter MinAmount
        if (request.MinAmount.HasValue)
        {
            query = query.Where(
                x => x.Amount >=
                     request.MinAmount.Value);
        }

        // Filter MaxAmount
        if (request.MaxAmount.HasValue)
        {
            query = query.Where(
                x => x.Amount <=
                     request.MaxAmount.Value);
        }

        // Search Description
        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            string keyword =
                request.Keyword.Trim().ToLower();

            query = query.Where(
                x => x.Description != null
                     && x.Description.ToLower()
                         .Contains(keyword));
        }

        int totalItems =
            await query.CountAsync();

        // Sorting
        if (request.SortBy.Equals(
                "amount",
                StringComparison.OrdinalIgnoreCase))
        {
            if (request.SortDirection.Equals(
                    "asc",
                    StringComparison.OrdinalIgnoreCase))
            {
                query = query
                    .OrderBy(x => x.Amount)
                    .ThenBy(x => x.Id);
            }
            else
            {
                query = query
                    .OrderByDescending(x => x.Amount)
                    .ThenByDescending(x => x.Id);
            }
        }
        else if (request.SortBy.Equals(
                     "createdAt",
                     StringComparison.OrdinalIgnoreCase))
        {
            if (request.SortDirection.Equals(
                    "asc",
                    StringComparison.OrdinalIgnoreCase))
            {
                query = query
                    .OrderBy(x => x.CreatedAt)
                    .ThenBy(x => x.Id);
            }
            else
            {
                query = query
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id);
            }
        }
        else
        {
            if (request.SortDirection.Equals(
                    "asc",
                    StringComparison.OrdinalIgnoreCase))
            {
                query = query
                    .OrderBy(x => x.TransactionDate)
                    .ThenBy(x => x.Id);
            }
            else
            {
                query = query
                    .OrderByDescending(x => x.TransactionDate)
                    .ThenByDescending(x => x.Id);
            }
        }

        int skip =
            (request.Page - 1) * request.PageSize;

        List<WalletTransaction> items =
            await query
                .Skip(skip)
                .Take(request.PageSize)
                .ToListAsync();

        return (items, totalItems);
    }

    public void Remove(WalletTransaction transaction)
    {
        _context.WalletTransactions
            .Remove(transaction);
    }
}
