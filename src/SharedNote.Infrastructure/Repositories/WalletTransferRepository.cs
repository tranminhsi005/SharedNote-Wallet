using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public class WalletTransferRepository
    : IWalletTransferRepository
{
    private readonly AppDbContext _context;

    public WalletTransferRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(WalletTransfer transfer)
    {
        await _context.WalletTransfers.AddAsync(transfer);
    }

    public async Task<WalletTransfer?> GetByIdAsync(Guid id)
    {
        return await _context.WalletTransfers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<WalletTransfer>> GetByWalletIdAsync(
        Guid walletId)
    {
        return await _context.WalletTransfers
            .AsNoTracking()
            .Where(x =>
                x.FromWalletId == walletId ||
                x.ToWalletId == walletId)
            .OrderByDescending(x => x.TransferDate)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync();
    }
}