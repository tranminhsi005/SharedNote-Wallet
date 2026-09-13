using SharedNote.Application.Common;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Notes;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Models.Notes;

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
        var userId =
            GetCurrentUserId();

        var page =
            query.Page < 1
                ? 1
                : query.Page;

        var pageSize =
            query.PageSize < 1
                ? 20
                : Math.Min(
                    query.PageSize,
                    MaxPageSize);

        var filter = new NoteFilter
        {
            OwnerId = userId,
            Search = query.Search,
            IsPinned = query.IsPinned,
            IsArchived = query.IsArchived,
            Page = page,
            PageSize = pageSize,
            SortBy = query.SortBy,
            SortDirection = query.SortDirection
        };

        var result = await _noteRepository.SearchAsync(filter, cancellationToken);

        var items = new List<NoteListItemResponse>();

        foreach (var note in result.Items)
        {
            items.Add(
                new NoteListItemResponse
                {
                    Id = note.Id,
                    OwnerId = note.OwnerId,
                    Title = note.Title,
                    Color = note.Color,
                    IsPinned = note.IsPinned,
                    IsArchived = note.IsArchived,
                    CreatedAt = note.CreatedAt,
                    UpdatedAt = note.UpdatedAt
                });
        }

        var totalPages = (int)Math.Ceiling((double)result.TotalItems / pageSize);

        return new PagedResult<NoteListItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = result.TotalItems,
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

    private async Task<Note> GetOwnedNoteAsync(
    Guid noteId,
    CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var note =
            await _noteRepository.GetByIdAsync(
                noteId,
                cancellationToken);

        if (note is null)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        if (note.OwnerId != userId)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        return note;
    }
    public async Task<List<TrashNoteResponse>> GetTrashAsync(
    CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var notes =
            await _noteRepository.GetTrashAsync(
                userId,
                cancellationToken);

        var result =
            new List<TrashNoteResponse>();

        foreach (var note in notes)
        {
            if (!note.DeletedAt.HasValue)
            {
                continue;
            }

            result.Add(
                new TrashNoteResponse
                {
                    Id = note.Id,
                    Title = note.Title,
                    Color = note.Color,
                    CreatedAt = note.CreatedAt,
                    UpdatedAt = note.UpdatedAt,
                    DeletedAt = note.DeletedAt.Value
                });
        }

        return result;
    }
    public async Task RestoreAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        var note =
            await GetOwnedNoteAsync(
                noteId,
                cancellationToken);

        if (!note.DeletedAt.HasValue)
        {
            throw new ConflictException(
                "Note is not in the trash.");
        }

        note.Restore();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
    public async Task PermanentDeleteAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        var note =
            await GetOwnedNoteAsync(
                noteId,
                cancellationToken);

        if (!note.DeletedAt.HasValue)
        {
            throw new ConflictException(
                "Only notes in the trash can be permanently deleted.");
        }

        _noteRepository.Remove(note);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
    public async Task UnarchiveAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        var note =
            await GetOwnedNoteAsync(
                noteId,
                cancellationToken);

        if (note.DeletedAt.HasValue)
        {
            throw new ConflictException(
                "Deleted note cannot be unarchived.");
        }

        note.Unarchive();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
    public async Task ArchiveAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        var note =
            await GetOwnedNoteAsync(
                noteId,
                cancellationToken);

        if (note.DeletedAt.HasValue)
        {
            throw new ConflictException(
                "Deleted note cannot be archived.");
        }

        note.Archive();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
    public async Task UnpinAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        var note =
            await GetOwnedNoteAsync(
                noteId,
                cancellationToken);

        if (note.DeletedAt.HasValue)
        {
            throw new ConflictException(
                "Deleted note cannot be unpinned.");
        }

        note.Unpin();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
    public async Task PinAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        var note =
            await GetOwnedNoteAsync(
                noteId,
                cancellationToken);

        if (note.DeletedAt.HasValue)
        {
            throw new ConflictException(
                "Deleted note cannot be pinned.");
        }

        note.Pin();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
}