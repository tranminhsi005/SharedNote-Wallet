using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Common.Helpers;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Authorization;

public sealed class NoteAccessService
    : INoteAccessService
{
    private readonly INoteRepository _noteRepository;
    private readonly INoteShareRepository _noteShareRepository;
    private readonly ICurrentUserService _currentUserService;

    public NoteAccessService(
        INoteRepository noteRepository,
        INoteShareRepository noteShareRepository,
        ICurrentUserService currentUserService)
    {
        _noteRepository = noteRepository;
        _noteShareRepository = noteShareRepository;
        _currentUserService = currentUserService;
    }

    public async Task<NoteAccessResult> CheckAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.GetRequiredUserId();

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

        if (note.OwnerId == userId)
        {
            return new NoteAccessResult
            {
                IsOwner = true,
                HasAccess = true,
                CanRead = true,
                CanComment = true,
                CanEdit = true,
                CanManage = true
            };
        }

        var share =
            await _noteShareRepository.GetAsync(
                noteId,
                userId,
                cancellationToken);

        if (share is null)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        return BuildAccessResult(
            share.Permission);
    }

    public async Task EnsureReadAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        // CheckAsync always returns CanRead = true or throws NotFoundException.
        await CheckAsync(noteId, cancellationToken);
    }

    public async Task EnsureCommentAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        var access =
            await CheckAsync(
                noteId,
                cancellationToken);

        if (!access.CanComment)
        {
            throw new ForbiddenException("You do not have permission to comment on this note.");
        }
    }

    public async Task EnsureEditAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        var access =
            await CheckAsync(
                noteId,
                cancellationToken);

        if (!access.CanEdit)
        {
            throw new ForbiddenException("You do not have permission to edit this note.");
        }
    }

    public async Task EnsureManageAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        var access =
            await CheckAsync(
                noteId,
                cancellationToken);

        if (!access.CanManage)
        {
            throw new ForbiddenException("You do not have permission to manage this note.");
        }
    }

    private static NoteAccessResult BuildAccessResult(
        NotePermission permission) => permission switch
    {
        NotePermission.Editor => new NoteAccessResult
        {
            IsOwner = false,
            HasAccess = true,
            Permission = permission,
            CanRead = true,
            CanComment = true,
            CanEdit = true,
            CanManage = false
        },
        NotePermission.Commenter => new NoteAccessResult
        {
            IsOwner = false,
            HasAccess = true,
            Permission = permission,
            CanRead = true,
            CanComment = true,
            CanEdit = false,
            CanManage = false
        },
        _ => new NoteAccessResult
        {
            IsOwner = false,
            HasAccess = true,
            Permission = NotePermission.Viewer,
            CanRead = true,
            CanComment = false,
            CanEdit = false,
            CanManage = false
        }
    };
}