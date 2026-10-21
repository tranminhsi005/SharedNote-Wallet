using SharedNote.Application.Authorization;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Sharing;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Services.Notifications;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Sharing;

public sealed class SharingService : ISharingService
{
    private readonly INoteRepository _noteRepository;
    private readonly INoteShareRepository _noteShareRepository;
    private readonly IUserRepository _userRepository;
    private readonly INoteAccessService _noteAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationWriter _notificationWriter;

    public SharingService(
        INoteRepository noteRepository,
        INoteShareRepository noteShareRepository,
        IUserRepository userRepository,
        INoteAccessService noteAccessService,
        IUnitOfWork unitOfWork,
        INotificationWriter notificationWriter)
    {
        _noteRepository = noteRepository;
        _noteShareRepository = noteShareRepository;
        _userRepository = userRepository;
        _noteAccessService = noteAccessService;
        _unitOfWork = unitOfWork;
        _notificationWriter = notificationWriter;
    }

    public async Task<SharedUserResponse> ShareAsync(
        Guid noteId,
        ShareNoteRequest request,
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

        var target =
            await _userRepository.GetByUsernameOrEmailAsync(
                request.UsernameOrEmail.Trim(),
                cancellationToken);

        if (target is null ||
            !target.IsActive)
        {
            throw new NotFoundException(
                "Target user was not found.");
        }

        if (target.Id == note.OwnerId)
        {
            throw new ConflictException(
                "The note owner cannot be shared with.");
        }

        var existing =
            await _noteShareRepository.GetAsync(
                noteId,
                target.Id,
                cancellationToken);

        if (existing is not null)
        {
            throw new ConflictException(
                "The note is already shared with this user.");
        }

        var share = new NoteShare(
            noteId,
            target.Id,
            request.Permission);

        await _noteShareRepository.AddAsync(share, cancellationToken);

        await _notificationWriter.NotifyAsync(
            target.Id,
            NotificationType.NoteShared,
            "Ghi chú được chia sẻ",
            "Một người dùng đã chia sẻ ghi chú với bạn.",
            cancellationToken,
            noteId);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(
            share,
            target);
    }

    public async Task<List<SharedUserResponse>> GetSharesAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        await _noteAccessService.EnsureManageAsync(
            noteId,
            cancellationToken);

        var shares =
            await _noteShareRepository.GetByNoteIdAsync(
                noteId,
                cancellationToken);

        var result =
            new List<SharedUserResponse>();

        foreach (var share in shares)
        {
            var user =
                await _userRepository.GetByIdAsync(
                    share.UserId,
                    cancellationToken);

            if (user is null)
            {
                continue;
            }

            result.Add(
                MapToResponse(
                    share,
                    user));
        }

        return result;
    }

    public async Task<SharedUserResponse> ChangePermissionAsync(
        Guid noteId,
        Guid userId,
        NotePermission permission,
        CancellationToken cancellationToken = default)
    {
        await _noteAccessService.EnsureManageAsync(
            noteId,
            cancellationToken);

        var share =
            await _noteShareRepository.GetAsync(
                noteId,
                userId,
                cancellationToken);

        if (share is null)
        {
            throw new NotFoundException(
                "Share was not found.");
        }

        share.ChangePermission(permission);

        await _notificationWriter.NotifyAsync(
            userId,
            NotificationType.PermissionChanged,
            "Quyền ghi chú đã thay đổi",
            "Quyền truy cập ghi chú được chia sẻ của bạn đã thay đổi.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var user =
            await _userRepository.GetByIdAsync(
                userId,
                cancellationToken);

        if (user is null)
        {
            throw new NotFoundException(
                "User was not found.");
        }

        return MapToResponse(
            share,
            user);
    }

    public async Task RevokeAsync(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await _noteAccessService.EnsureManageAsync(
            noteId,
            cancellationToken);

        var share =
            await _noteShareRepository.GetAsync(
                noteId,
                userId,
                cancellationToken);

        if (share is null)
        {
            throw new NotFoundException(
                "Share was not found.");
        }
        await _notificationWriter.NotifyAsync(
            userId,
            NotificationType.ShareRevoked,
            "Đã thu hồi quyền truy cập",
            "Quyền truy cập ghi chú được chia sẻ của bạn đã bị thu hồi.",
            cancellationToken);

        _noteShareRepository.Remove(
            share);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private static SharedUserResponse MapToResponse(
        NoteShare share,
        Domain.Entities.User user)
    {
        return new SharedUserResponse
        {
            UserId = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Permission = share.Permission,
            CreatedAt = share.CreatedAt,
            UpdatedAt = share.UpdatedAt
        };
    }
}
