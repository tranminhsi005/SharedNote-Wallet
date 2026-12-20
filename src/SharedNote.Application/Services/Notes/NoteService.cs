using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Authorization;
using SharedNote.Application.Common;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Notes;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Models;
using SharedNote.Application.Models.Notes;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Notes;

public sealed class NoteService : INoteService
{
    private const int MaxPageSize = 100;

    private readonly INoteRepository _noteRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INoteAccessService _noteAccessService;
    private readonly INoteShareRepository _noteShareRepository;

    public NoteService(
    INoteRepository noteRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork,
    INoteAccessService noteAccessService,
    INoteShareRepository noteShareRepository)
    {
        _noteRepository = noteRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _noteAccessService = noteAccessService;
        _noteShareRepository = noteShareRepository;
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

        var expiresAt = NormalizeUtc(request.ExpiresAt);
        if (expiresAt.HasValue && expiresAt.Value <= DateTime.UtcNow)
            throw new ConflictException("Thời hạn ghi chú phải nằm trong tương lai.");

        var recurrenceAt = NormalizeUtc(request.RecurrenceAt);

        var note = new Note(
            userId,
            title,
            content,
            color,
            expiresAt,
            request.HasRecurringReminder,
            request.RecurrenceUnit,
            request.RecurrenceInterval,
            recurrenceAt);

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
            UserId = userId,
            IncludeShared = true,
            Search = query.Search,
            IsPinned = query.IsPinned,
            IsExpired = query.IsExpired,
            Page = page,
            PageSize = pageSize,
            SortBy = query.SortBy,
            SortDirection = query.SortDirection
        };

        var result = await _noteRepository.SearchAsync(filter, cancellationToken);

        var items =
    new List<NoteListItemResponse>();

        foreach (var item in result.Items)
        {
            items.Add(
                new NoteListItemResponse
                {
                    Id = item.Note.Id,
                    OwnerId = item.Note.OwnerId,
                    Title = item.Note.Title,
                    Content = item.Note.Content,
                    Color = item.Note.Color,
                    IsPinned = item.Note.IsPinned,
                    ExpiresAt = item.ExpiresAt,
                    IsExpired = item.IsExpired,
                    HasRecurringReminder = item.Note.HasRecurringReminder,
                    Permission = item.Permission,
                    IsOwner = item.Permission is null,
                    CanEdit = item.Permission is null || item.Permission == NotePermission.Editor,
                    CanManage = item.Permission is null,
                    CreatedAt = item.Note.CreatedAt,
                    UpdatedAt = item.Note.UpdatedAt
                    ,NextTodoDueDate = item.NextTodoDueDate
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
        var access =
            await _noteAccessService.CheckAsync(
            noteId,
            cancellationToken);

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

        return MapToResponse(note, access);
    }

    public async Task<NoteResponse> UpdateAsync(
    Guid noteId,
    UpdateNoteRequest request,
    CancellationToken cancellationToken = default)
    {
        await _noteAccessService.EnsureEditAsync(
            noteId,
            cancellationToken);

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

        var expiresAt = NormalizeUtc(request.ExpiresAt);
        if (expiresAt.HasValue && expiresAt.Value <= DateTime.UtcNow)
            throw new ConflictException("Thời hạn ghi chú phải nằm trong tương lai.");

        var recurrenceAt = NormalizeUtc(request.RecurrenceAt);

        note.Update(
            request.Title.Trim(),
            request.Content.Trim(),
            NormalizeNullable(request.Color),
            expiresAt,
            request.HasRecurringReminder,
            request.RecurrenceUnit,
            request.RecurrenceInterval,
            recurrenceAt);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(note);
    }

    public async Task DeleteAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        await _noteAccessService.EnsureManageAsync(
            noteId,
            cancellationToken);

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

        note.SoftDelete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task HideSharedAsync(Guid noteId, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var share = await _noteShareRepository.GetAsync(noteId, userId, cancellationToken);
        if (share is null)
            throw new NotFoundException("Ghi chú chia sẻ không tồn tại trong danh sách của bạn.");
        _noteShareRepository.Remove(share);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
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

    private static DateTime? NormalizeUtc(DateTime? value)
    {
        if (!value.HasValue)
            return null;

        return value.Value.Kind == DateTimeKind.Local
            ? value.Value.ToUniversalTime()
            : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
    }

    private static NoteResponse MapToResponse(
    Note note,
    NoteAccessResult? access = null)
    {
        return new NoteResponse
        {
            Id = note.Id,
            OwnerId = note.OwnerId,
            Permission = access?.Permission,
            IsOwner = access?.IsOwner ?? true,
            CanManage = access?.CanManage ?? true,
            CanEdit = access?.CanEdit ?? true,
            CanComment = access?.CanComment ?? true,
            Title = note.Title,
            Content = note.Content,
            Color = note.Color,
            IsPinned = note.IsPinned,
            CreatedAt = note.CreatedAt,
            UpdatedAt = note.UpdatedAt,
            ExpiresAt = note.ExpiresAt,
            IsExpired = IsExpired(note),
            HasRecurringReminder = note.HasRecurringReminder,
            RecurrenceUnit = note.RecurrenceUnit,
            RecurrenceInterval = note.RecurrenceInterval,
            RecurrenceAt = note.RecurrenceAt
        };
    }

    private static bool IsExpired(Note note)
    {
        var now = DateTime.UtcNow;
        return (note.ExpiresAt.HasValue && note.ExpiresAt.Value <= now)
            || note.Todos.Any(todo =>
                !todo.IsCompleted &&
                todo.DueDate.HasValue &&
                todo.DueDate.Value <= now);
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

    private async Task<Note> GetAccessibleNoteAsync(
        Guid noteId,
        CancellationToken cancellationToken)
    {
        await _noteAccessService.EnsureReadAsync(
            noteId,
            cancellationToken);

        var note = await _noteRepository.GetByIdAsync(
            noteId,
            cancellationToken);

        if (note is null || note.DeletedAt.HasValue)
        {
            throw new NotFoundException("Note was not found.");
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
    public async Task UnpinAsync(
    Guid noteId,
    CancellationToken cancellationToken = default)
    {
        var note =
            await GetAccessibleNoteAsync(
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
            await GetAccessibleNoteAsync(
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
