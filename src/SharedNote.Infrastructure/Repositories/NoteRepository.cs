using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Models;
using SharedNote.Application.Models.Notes;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Repositories;

public sealed class NoteRepository : INoteRepository
{
    private readonly AppDbContext _context;

    public NoteRepository(
        AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Note note,
        CancellationToken cancellationToken = default)
    {
        await _context.Notes.AddAsync(
            note,
            cancellationToken);
    }

    public Task<Note?> GetByIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        return _context.Notes
            .Include(x => x.Todos)
            .FirstOrDefaultAsync(
                x => x.Id == noteId,
                cancellationToken);
    }

    public async Task<NoteQueryResult> SearchAsync(
        NoteFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Notes
             .AsNoTracking()
             .Where(x =>
                 x.DeletedAt == null &&
                 (
                     x.OwnerId == filter.UserId ||
                     (
                         filter.IncludeShared &&
                         x.Shares.Any(s =>
                             s.UserId == filter.UserId)
                     )
                 ));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search =
                filter.Search.Trim();

            query = query.Where(x =>
                x.Title.Contains(search) ||
                x.Content.Contains(search));
        }

        if (filter.IsPinned.HasValue)
        {
            query = query.Where(x =>
                x.IsPinned == filter.IsPinned.Value);
        }

        if (filter.IsExpired.HasValue)
        {
            var now = DateTime.UtcNow;
            query = filter.IsExpired.Value
                ? query.Where(x =>
                    (x.ExpiresAt.HasValue && x.ExpiresAt.Value <= now)
                    || x.Todos.Any(todo =>
                        !todo.IsCompleted &&
                        todo.DueDate.HasValue &&
                        todo.DueDate.Value <= now))
                : query.Where(x =>
                    (!x.ExpiresAt.HasValue || x.ExpiresAt.Value > now)
                    && !x.Todos.Any(todo =>
                        !todo.IsCompleted &&
                        todo.DueDate.HasValue &&
                        todo.DueDate.Value <= now));
        }

        var sortBy =
            filter.SortBy
                .Trim()
                .ToLowerInvariant();

        var sortDirection =
            filter.SortDirection
                .Trim()
                .ToLowerInvariant();

        var descending =
            sortDirection == "desc";

        if (sortBy == "createdat")
        {
            query = descending
                ? query.OrderByDescending(
                    x => x.CreatedAt)
                : query.OrderBy(
                    x => x.CreatedAt);
        }
        else if (sortBy == "title")
        {
            query = descending
                ? query.OrderByDescending(
                    x => x.Title)
                : query.OrderBy(
                    x => x.Title);
        }
        else
        {
            query = descending
                ? query.OrderByDescending(
                    x => x.UpdatedAt)
                : query.OrderBy(
                    x => x.UpdatedAt);
        }

        var totalItems =
            await query.CountAsync(
                cancellationToken);

        var items =
    await query
        .Skip(
            (filter.Page - 1) *
            filter.PageSize)
        .Take(filter.PageSize)
        .Select(x =>
            new NoteListItemData
            {
                Note = x,

                Permission =
                    x.OwnerId == filter.UserId
                        ? null
                        : x.Shares
                            .Where(s =>
                                s.UserId ==
                                filter.UserId)
                            .Select(s =>
                                (NotePermission?)s.Permission)
                            .FirstOrDefault()
                ,
                ExpiresAt = x.ExpiresAt,
                IsExpired = (x.ExpiresAt.HasValue && x.ExpiresAt.Value <= DateTime.UtcNow)
                    || x.Todos.Any(todo =>
                        !todo.IsCompleted &&
                        todo.DueDate.HasValue &&
                        todo.DueDate.Value <= DateTime.UtcNow)
                ,NextTodoDueDate = x.Todos.Where(todo => todo.DueDate.HasValue && !todo.IsCompleted).Min(todo => (DateTime?)todo.DueDate)
            })
        .ToListAsync(
            cancellationToken);

        return new NoteQueryResult
        {
            Items = items,
            TotalItems = totalItems
        };
    }

    public Task<List<Note>> GetTrashAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        return _context.Notes
            .AsNoTracking()
            .Where(x =>
                x.OwnerId == ownerId &&
                x.DeletedAt != null)
            .OrderByDescending(x => x.DeletedAt)
            .ToListAsync(
                cancellationToken);
    }

    public void Remove(Note note)
    {
        _context.Notes.Remove(note);
    }
}
