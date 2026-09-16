using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class CommentRepository
    : ICommentRepository
{
    private readonly AppDbContext _context;

    public CommentRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Comment comment,
        CancellationToken cancellationToken = default)
    {
        await _context.Comments.AddAsync(
            comment,
            cancellationToken);
    }

    public Task<Comment?> GetByIdAsync(
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        return _context.Comments
            .FirstOrDefaultAsync(
                x => x.Id == commentId,
                cancellationToken);
    }

    public Task<List<Comment>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        return _context.Comments
            .AsNoTracking()
            .Where(x =>
                x.NoteId == noteId &&
                x.DeletedAt == null)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(
                cancellationToken);
    }

    public void Remove(Comment comment)
    {
        _context.Comments.Remove(comment);
    }
}