using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class TodoRepository : ITodoRepository
{
    private readonly AppDbContext _context;

    public TodoRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Todo todo,
        CancellationToken cancellationToken = default)
    {
        await _context.Todos.AddAsync(
            todo,
            cancellationToken);
    }

    public Task<Todo?> GetByIdAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        return _context.Todos
            .FirstOrDefaultAsync(
                x => x.Id == todoId,
                cancellationToken);
    }

    public Task<List<Todo>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        return _context.Todos
            .AsNoTracking()
            .Where(x => x.NoteId == noteId)
            .OrderBy(x => x.Position)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public void Remove(Todo todo)
    {
        _context.Todos.Remove(todo);
    }
}