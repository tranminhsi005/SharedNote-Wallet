using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class WalletCategoryRepository
    : IWalletCategoryRepository
{
    private readonly AppDbContext _context;

    public WalletCategoryRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public Task<WalletCategory?> GetByIdAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        return _context.WalletCategories
            .FirstOrDefaultAsync(
                x => x.Id == categoryId,
                cancellationToken);
    }

    public Task<List<WalletCategory>> GetByWalletIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        return _context.WalletCategories
            .AsNoTracking()
            .Where(x =>
                x.WalletId == walletId &&
                x.IsActive)
            .OrderBy(x => x.Type)
            .ThenBy(x => x.Name)
            .ToListAsync(
                cancellationToken);
    }

    public Task<bool> ExistsByNameAsync(
        Guid walletId,
        string name,
        CancellationToken cancellationToken = default)
    {
        return _context.WalletCategories
            .AnyAsync(
                x =>
                    x.WalletId == walletId &&
                    x.Name == name &&
                    x.IsActive,
                cancellationToken);
    }

    public async Task AddAsync(
        WalletCategory category,
        CancellationToken cancellationToken = default)
    {
        await _context.WalletCategories.AddAsync(
            category,
            cancellationToken);
    }

    public void Remove(WalletCategory category)
    {
        _context.WalletCategories.Remove(category);
    }
}