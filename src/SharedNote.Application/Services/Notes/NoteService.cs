using SharedNote.Application.Authorization;
using SharedNote.Application.Common;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Common.Helpers;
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
        var userId = _currentUserService.GetRequiredUserId();

        var title = request.Title.Trim();

        var content = request.Content.Trim();

        var color = InputNormalizer.NormalizeNullable(
            request.Color);

        var expiresAt = InputNormalizer.NormalizeToUtc(request.ExpiresAt);
        if (expiresAt.HasValue && expiresAt.Value <= DateTime.UtcNow)
            throw new ConflictException("Thời hạn ghi chú phải nằm trong tương lai.");

        var recurrenceAt = InputNormalizer.NormalizeToUtc(request.RecurrenceAt);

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
        var userId = _currentUserService.GetRequiredUserId();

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

        var items = result.Items.Select(item => new NoteListItemResponse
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
            UpdatedAt = item.Note.UpdatedAt,
            NextTodoDueDate = item.NextTodoDueDate,
            TotalTodoCount = item.TotalTodoCount,
            CompletedTodoCount = item.CompletedTodoCount
        }).ToList();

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

        var expiresAt = InputNormalizer.NormalizeToUtc(request.ExpiresAt);
        if (expiresAt.HasValue && expiresAt.Value <= DateTime.UtcNow)
            throw new ConflictException("Thời hạn ghi chú phải nằm trong tương lai.");

        var recurrenceAt = InputNormalizer.NormalizeToUtc(request.RecurrenceAt);

        note.Update(
            request.Title.Trim(),
            request.Content.Trim(),
            InputNormalizer.NormalizeNullable(request.Color),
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
        var userId = _currentUserService.GetRequiredUserId();
        var share = await _noteShareRepository.GetAsync(noteId, userId, cancellationToken);
        if (share is null)
            throw new NotFoundException("Ghi chú chia sẻ không tồn tại trong danh sách của bạn.");
        _noteShareRepository.Remove(share);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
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
            RecurrenceAt = note.RecurrenceAt,
            TotalTodoCount = note.Todos.Count,
            CompletedTodoCount = note.Todos.Count(todo => todo.IsCompleted)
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
        var userId = _currentUserService.GetRequiredUserId();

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
        var userId = _currentUserService.GetRequiredUserId();

        var notes =
            await _noteRepository.GetTrashAsync(
                userId,
                cancellationToken);

        return notes
            .Where(note => note.DeletedAt.HasValue)
            .Select(note => new TrashNoteResponse
            {
                Id = note.Id,
                Title = note.Title,
                Color = note.Color,
                CreatedAt = note.CreatedAt,
                UpdatedAt = note.UpdatedAt,
                DeletedAt = note.DeletedAt!.Value
            })
            .ToList();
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

        note.Pin();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }
}
