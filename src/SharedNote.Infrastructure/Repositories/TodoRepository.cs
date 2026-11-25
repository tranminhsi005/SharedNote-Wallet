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
            .Include(x => x.Note)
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

    public async Task<List<Todo>> GetCalendarAsync(
        Guid userId,
        SharedNote.Application.DTOs.Todos.TodoQuery query,
        CancellationToken cancellationToken = default)
    {
        var todos = _context.Todos
            .AsNoTracking()
            .Include(x => x.Note)
            .Where(x =>
                x.Note.DeletedAt == null &&
                (x.Note.OwnerId == userId ||
                 x.Note.Shares.Any(s => s.UserId == userId)));

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            todos = todos.Where(x => x.Title.Contains(search) ||
                (x.Description != null && x.Description.Contains(search)));
        }

        if (query.IsCompleted.HasValue)
            todos = todos.Where(x => x.IsCompleted == query.IsCompleted.Value);
        if (query.Priority.HasValue)
            todos = todos.Where(x => x.Priority == query.Priority.Value);

        if (query.IsOverdue.HasValue)
        {
            var now = DateTime.UtcNow;
            todos = query.IsOverdue.Value
                ? todos.Where(x => !x.IsCompleted && x.DueDate.HasValue && x.DueDate < now)
                : todos.Where(x => x.IsCompleted || !x.DueDate.HasValue || x.DueDate >= now);
        }

        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        var result = await todos.ToListAsync(cancellationToken);

        if (query.FromDate.HasValue)
        {
            var from = query.FromDate.Value.Date;
            result = result.Where(x => x.DueDate.HasValue && x.DueDate.Value >= from).ToList();
        }
        if (query.ToDate.HasValue)
        {
            var toExclusive = query.ToDate.Value.Date.AddDays(1);
            result = result.Where(x => x.DueDate.HasValue && x.DueDate.Value < toExclusive).ToList();
        }

        return (query.SortBy ?? "dueDate").ToLowerInvariant() == "createdat"
            ? (descending ? result.OrderByDescending(x => x.CreatedAt) : result.OrderBy(x => x.CreatedAt)).ToList()
            : (descending ? result.OrderByDescending(x => x.DueDate) : result.OrderBy(x => x.DueDate)).ToList();
    }

    public void Remove(Todo todo)
    {
        _context.Todos.Remove(todo);
    }
}
