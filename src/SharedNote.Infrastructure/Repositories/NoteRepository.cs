using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class NoteRepository : INoteRepository
{
    private readonly AppDbContext _context;

    public NoteRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Note note, CancellationToken cancellationToken = default)
    {
        await _context.Notes.AddAsync(note, cancellationToken);
    }

    public Task<Note?> GetByIdAsync(Guid noteId, CancellationToken cancellationToken = default)
    {
        return _context.Notes
            .FirstOrDefaultAsync(x => x.Id == noteId, cancellationToken);
    }

    public IQueryable<Note> Query()
    {
        return _context.Notes.AsNoTracking();
    }

    public void Remove(Note note)
    {
        _context.Notes.Remove(note);
    }
}