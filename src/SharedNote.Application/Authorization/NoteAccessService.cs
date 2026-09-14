using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;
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
        var access =
            await CheckAsync(
                noteId,
                cancellationToken);

        if (!access.CanRead)
        {
            throw new ForbiddenException("You do not have permission to view this note.");
        }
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

    private Guid GetCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedException(
                "Authentication is required.");
        }

        var userId =
            _currentUserService.UserId;

        if (!userId.HasValue)
        {
            throw new UnauthorizedException(
                "Authentication is invalid.");
        }

        return userId.Value;
    }

    private static NoteAccessResult BuildAccessResult(
        NotePermission permission)
    {
        if (permission == NotePermission.Editor)
        {
            return new NoteAccessResult
            {
                IsOwner = false,
                HasAccess = true,
                Permission = permission,
                CanRead = true,
                CanComment = true,
                CanEdit = true,
                CanManage = false
            };
        }

        if (permission == NotePermission.Commenter)
        {
            return new NoteAccessResult
            {
                IsOwner = false,
                HasAccess = true,
                Permission = permission,
                CanRead = true,
                CanComment = true,
                CanEdit = false,
                CanManage = false
            };
        }

        return new NoteAccessResult
        {
            IsOwner = false,
            HasAccess = true,
            Permission = NotePermission.Viewer,
            CanRead = true,
            CanComment = false,
            CanEdit = false,
            CanManage = false
        };
    }
}