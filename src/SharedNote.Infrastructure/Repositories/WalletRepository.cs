using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class WalletRepository
    : IWalletRepository
{
    private readonly AppDbContext _context;

    public WalletRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Wallet wallet,
        CancellationToken cancellationToken = default)
    {
        await _context.Wallets.AddAsync(
            wallet,
            cancellationToken);
    }

    public Task<Wallet?> GetByIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        return _context.Wallets
            .FirstOrDefaultAsync(
                x => x.Id == walletId,
                cancellationToken);
    }

    public Task<List<Wallet>> GetAccessibleAsync(
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        return _context.Wallets
            .AsNoTracking()
            .Where(x =>
                x.IsActive &&
                (
                    x.OwnerId == userId ||
                    _context.WalletMembers.Any(
                        m =>
                            m.WalletId == x.Id &&
                            m.UserId == userId &&
                            m.IsActive)
                ))
            .OrderByDescending(x => x.UpdatedAt)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<Wallet?> GetByIdForUpdateAsync(Guid id)
    {
        return await _context.Wallets
            .FirstOrDefaultAsync(x => x.Id == id);
    }
}