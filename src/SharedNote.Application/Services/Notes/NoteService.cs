using SharedNote.Application.Common;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Notes;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace SharedNote.Application.Services.Notes;

public sealed class NoteService : INoteService
{
    private const int MaxPageSize = 100;

    private readonly INoteRepository _noteRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public NoteService(
        INoteRepository noteRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _noteRepository = noteRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<NoteResponse> CreateAsync(
        CreateNoteRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var title = request.Title.Trim();

        var content = request.Content.Trim();

        var color = NormalizeNullable(
            request.Color);

        var note = new Note(
            userId,
            title,
            content,
            color);

        await _noteRepository.AddAsync(
            note,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(note);
    }

    public async Task<PagedResult<NoteListItemResponse>> GetAllAsync(
        NoteQuery query,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var page = query.Page < 1
            ? 1
            : query.Page;

        var pageSize = query.PageSize < 1
            ? 20
            : Math.Min(
                query.PageSize,
                MaxPageSize);

        var notes = _noteRepository
            .Query()
            .Where(x =>
                x.OwnerId == userId &&
                x.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search =
                query.Search.Trim();

            notes = notes.Where(x =>
                x.Title.Contains(search) ||
                x.Content.Contains(search));
        }

        if (query.IsPinned.HasValue)
        {
            notes = notes.Where(x =>
                x.IsPinned == query.IsPinned.Value);
        }

        if (query.IsArchived.HasValue)
        {
            notes = notes.Where(x =>
                x.IsArchived == query.IsArchived.Value);
        }

        notes = ApplySorting(
            notes,
            query.SortBy,
            query.SortDirection);

        var totalItems =
            await notes.CountAsync(
                cancellationToken);

        var items =
            await notes
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x =>
                    new NoteListItemResponse
                    {
                        Id = x.Id,
                        OwnerId = x.OwnerId,
                        Title = x.Title,
                        Color = x.Color,
                        IsPinned = x.IsPinned,
                        IsArchived = x.IsArchived,
                        CreatedAt = x.CreatedAt,
                        UpdatedAt = x.UpdatedAt
                    })
                .ToListAsync(
                    cancellationToken);

        var totalPages =
            (int)Math.Ceiling(
                (double)totalItems / pageSize);

        return new PagedResult<NoteListItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalPages
        };
    }

    public async Task<NoteResponse> GetByIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var note =
            await _noteRepository.GetByIdAsync(
                noteId,
                cancellationToken);

        if (note is null ||
            note.DeletedAt.HasValue)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        if (note.OwnerId != userId)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        return MapToResponse(note);
    }

    public async Task<NoteResponse> UpdateAsync(
        Guid noteId,
        UpdateNoteRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var note =
            await _noteRepository.GetByIdAsync(
                noteId,
                cancellationToken);

        if (note is null ||
            note.DeletedAt.HasValue)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        if (note.OwnerId != userId)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        note.Update(
            request.Title.Trim(),
            request.Content.Trim(),
            NormalizeNullable(request.Color));

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(note);
    }

    public async Task DeleteAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var note =
            await _noteRepository.GetByIdAsync(
                noteId,
                cancellationToken);

        if (note is null ||
            note.DeletedAt.HasValue)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        if (note.OwnerId != userId)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        note.SoftDelete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private Guid GetCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedException(
                "Authentication is required.");
        }

        var userId = _currentUserService.UserId;

        if (!userId.HasValue)
        {
            throw new UnauthorizedException(
                "Authentication is invalid.");
        }

        return userId.Value;
    }

    private static IQueryable<Note> ApplySorting(
    IQueryable<Note> notes,
    string sortBy,
    string sortDirection)
    {
        var descending =
            sortDirection.Trim().ToLowerInvariant() == "desc";

        return sortBy.Trim().ToLowerInvariant() switch
        {
            "createdat" =>
                descending
                    ? notes.OrderByDescending(x => x.CreatedAt)
                    : notes.OrderBy(x => x.CreatedAt),

            "title" =>
                descending
                    ? notes.OrderByDescending(x => x.Title)
                    : notes.OrderBy(x => x.Title),

            "updatedat" =>
                descending
                    ? notes.OrderByDescending(x => x.UpdatedAt)
                    : notes.OrderBy(x => x.UpdatedAt),

            _ =>
                notes.OrderByDescending(
                    x => x.UpdatedAt)
        };
    }

    private static string? NormalizeNullable(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static NoteResponse MapToResponse(
        Note note)
    {
        return new NoteResponse
        {
            Id = note.Id,
            OwnerId = note.OwnerId,
            Title = note.Title,
            Content = note.Content,
            Color = note.Color,
            IsPinned = note.IsPinned,
            IsArchived = note.IsArchived,
            CreatedAt = note.CreatedAt,
            UpdatedAt = note.UpdatedAt
        };
    }
}