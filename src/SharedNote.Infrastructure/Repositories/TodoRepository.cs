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

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            result = result
                .Where(x =>
                    x.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (x.Description != null && x.Description.Contains(search, StringComparison.OrdinalIgnoreCase)) ||
                    (x.Note != null && x.Note.Title.Contains(search, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        if (query.FromDate.HasValue)
        {
            var fromRaw = query.FromDate.Value;
            var fromUtc = fromRaw.Kind switch
            {
                DateTimeKind.Utc => fromRaw,
                DateTimeKind.Local => fromRaw.ToUniversalTime(),
                _ => DateTime.SpecifyKind(fromRaw, DateTimeKind.Utc)
            };
            result = result.Where(x => x.DueDate.HasValue && x.DueDate.Value >= fromUtc).ToList();
        }
        if (query.ToDate.HasValue)
        {
            var toRaw = query.ToDate.Value;
            if (toRaw.Kind == DateTimeKind.Unspecified && toRaw.TimeOfDay == TimeSpan.Zero)
            {
                var toExclusive = DateTime.SpecifyKind(toRaw.Date.AddDays(1), DateTimeKind.Utc);
                result = result.Where(x => x.DueDate.HasValue && x.DueDate.Value < toExclusive).ToList();
            }
            else
            {
                var toUtc = toRaw.Kind switch
                {
                    DateTimeKind.Utc => toRaw,
                    DateTimeKind.Local => toRaw.ToUniversalTime(),
                    _ => DateTime.SpecifyKind(toRaw, DateTimeKind.Utc)
                };
                result = result.Where(x => x.DueDate.HasValue && x.DueDate.Value <= toUtc).ToList();
            }
        }

        if (string.Equals(query.SortBy, "createdAt", StringComparison.OrdinalIgnoreCase))
        {
            return (descending
                ? result.OrderByDescending(x => x.CreatedAt)
                : result.OrderBy(x => x.CreatedAt)).ToList();
        }

        return (descending
            ? result.OrderBy(x => x.DueDate.HasValue ? 0 : 1).ThenByDescending(x => x.DueDate).ThenByDescending(x => x.Priority)
            : result.OrderBy(x => x.DueDate.HasValue ? 0 : 1).ThenBy(x => x.DueDate).ThenByDescending(x => x.Priority)).ToList();
    }

    public void Remove(Todo todo)
    {
        _context.Todos.Remove(todo);
    }
}
