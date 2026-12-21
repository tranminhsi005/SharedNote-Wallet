using SharedNote.Application.Authorization;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Common.Helpers;
using SharedNote.Application.DTOs.Comments;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Services.Audit;
using SharedNote.Application.Services.Notifications;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Services.Comments;

public sealed class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;
    private readonly INoteRepository _noteRepository;
    private readonly IUserRepository _userRepository;
    private readonly INoteAccessService _noteAccessService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationWriter _notificationWriter;

    public CommentService(
        ICommentRepository commentRepository,
        INoteRepository noteRepository,
        IUserRepository userRepository,
        INoteAccessService noteAccessService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IAuditLogService auditLogService,
        INotificationWriter notificationWriter)
    {
        _commentRepository = commentRepository;
        _noteRepository = noteRepository;
        _userRepository = userRepository;
        _noteAccessService = noteAccessService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _auditLogService = auditLogService;
        _notificationWriter = notificationWriter;
    }

    public async Task<CommentResponse> CreateAsync(
        Guid noteId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.GetRequiredUserId();

        await _noteAccessService.EnsureCommentAsync(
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

        var user =
            await _userRepository.GetByIdAsync(
                userId,
                cancellationToken);

        if (user is null ||
            !user.IsActive)
        {
            throw new NotFoundException(
                "User was not found.");
        }

        var content =
            request.Content.Trim();

        var comment = new Comment(
            noteId,
            userId,
            content);

        await _commentRepository.AddAsync(
            comment,
            cancellationToken);

        await _auditLogService.LogAsync(
            AuditAction.CreateComment,
            "Comment",
            comment.Id,
            comment.NoteId,
            null,
            cancellationToken);

        if (note.OwnerId != userId)
        {
            await _notificationWriter.NotifyAsync(
                note.OwnerId,
                NotificationType.CommentAdded,
                "Bình luận mới",
                user.Username + " đã bình luận trên ghi chú của bạn.",
                cancellationToken,
                note.Id,
                comment.Id);
        }


        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(comment, user, true, true);
    }

    public async Task<List<CommentResponse>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        // CheckAsync enforces read access and throws before loading comments.
        var access = await _noteAccessService.CheckAsync(
            noteId,
            cancellationToken);

        var comments =
            await _commentRepository.GetByNoteIdAsync(
                noteId,
                cancellationToken);

        var result =
            new List<CommentResponse>();

        var currentUserId = _currentUserService.GetRequiredUserId();

        foreach (var comment in comments)
        {
            var user =
                await _userRepository.GetByIdAsync(
                    comment.UserId,
                    cancellationToken);

            if (user is null)
            {
                continue;
            }

            result.Add(
                MapToResponse(
                    comment,
                    user,
                    comment.UserId == currentUserId || access.IsOwner,
                    comment.UserId == currentUserId || access.IsOwner));
        }

        return result;
    }

    public async Task<CommentResponse> UpdateAsync(
        Guid commentId,
        UpdateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var comment = await GetManageableCommentAsync(
            commentId,
            "You do not have permission to edit this comment.",
            cancellationToken);

        comment.Update(
            request.Content.Trim());

        await _auditLogService.LogAsync(
            AuditAction.UpdateComment,
            "Comment",
            comment.Id,
            comment.NoteId,
            null,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var user =
            await _userRepository.GetByIdAsync(
                comment.UserId,
                cancellationToken);

        if (user is null)
        {
            throw new NotFoundException(
                "User was not found.");
        }

        return MapToResponse(comment, user, true, true);
    }

    public async Task DeleteAsync(
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        var comment = await GetManageableCommentAsync(
            commentId,
            "You do not have permission to delete this comment.",
            cancellationToken);

        comment.SoftDelete();

        await _auditLogService.LogAsync(
            AuditAction.DeleteComment,
            "Comment",
            comment.Id,
            comment.NoteId,
            null,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<Comment> GetManageableCommentAsync(
        Guid commentId,
        string forbiddenMessage,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.GetRequiredUserId();

        var comment = await GetCommentAsync(commentId, cancellationToken);

        var access = await _noteAccessService.CheckAsync(comment.NoteId, cancellationToken);

        if (comment.UserId != currentUserId && !access.IsOwner)
            throw new ForbiddenException(forbiddenMessage);

        return comment;
    }

    private async Task<Comment> GetCommentAsync(
        Guid commentId,
        CancellationToken cancellationToken)
    {
        var comment =
            await _commentRepository.GetByIdAsync(
                commentId,
                cancellationToken);

        if (comment is null ||
            comment.DeletedAt.HasValue)
        {
            throw new NotFoundException(
                "Comment was not found.");
        }

        return comment;
    }

    private static CommentResponse MapToResponse(
        Comment comment,
        Domain.Entities.User user,
        bool canEdit,
        bool canDelete)
    {
        return new CommentResponse
        {
            Id = comment.Id,
            NoteId = comment.NoteId,
            UserId = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Content = comment.Content,
            CanEdit = canEdit,
            CanDelete = canDelete,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };
    }
}
