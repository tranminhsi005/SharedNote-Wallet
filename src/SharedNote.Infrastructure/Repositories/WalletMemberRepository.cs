using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class WalletMemberRepository
    : IWalletMemberRepository
{
    private readonly AppDbContext _context;

    public WalletMemberRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public Task<WalletMember?> GetAsync(
        Guid walletId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.WalletMembers
            .FirstOrDefaultAsync(
                x =>
                    x.WalletId == walletId &&
                    x.UserId == userId,
                cancellationToken);
    }

    public Task<List<WalletMember>> GetByWalletIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        return _context.WalletMembers
            .AsNoTracking()
            .Where(x =>
                x.WalletId == walletId &&
                x.IsActive)
            .OrderBy(x => x.JoinedAt)
            .ToListAsync(
                cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid walletId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.WalletMembers
            .AnyAsync(
                x =>
                    x.WalletId == walletId &&
                    x.UserId == userId &&
                    x.IsActive,
                cancellationToken);
    }

    public async Task AddAsync(
        WalletMember member,
        CancellationToken cancellationToken = default)
    {
        await _context.WalletMembers.AddAsync(
            member,
            cancellationToken);
    }

    public void Remove(WalletMember member)
    {
        _context.WalletMembers.Remove(member);
    }
}