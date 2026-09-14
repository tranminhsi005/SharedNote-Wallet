using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class NoteShareRepository
    : INoteShareRepository
{
    private readonly AppDbContext _context;

    public NoteShareRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public Task<NoteShare?> GetAsync(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.NoteShares
            .FirstOrDefaultAsync(
                x =>
                    x.NoteId == noteId &&
                    x.UserId == userId,
                cancellationToken);
    }

    public Task<List<NoteShare>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        return _context.NoteShares
            .AsNoTracking()
            .Where(x => x.NoteId == noteId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(
                cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.NoteShares
            .AnyAsync(
                x =>
                    x.NoteId == noteId &&
                    x.UserId == userId,
                cancellationToken);
    }

    public async Task AddAsync(
        NoteShare share,
        CancellationToken cancellationToken = default)
    {
        await _context.NoteShares.AddAsync(
            share,
            cancellationToken);
    }

    public void Remove(NoteShare share)
    {
        _context.NoteShares.Remove(share);
    }
}