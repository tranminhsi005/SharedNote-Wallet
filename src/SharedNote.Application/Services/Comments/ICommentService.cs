using SharedNote.Application.DTOs.Comments;

namespace SharedNote.Application.Services.Comments;

public interface ICommentService
{
    Task<CommentResponse> CreateAsync(
        Guid noteId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default);

    Task<List<CommentResponse>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task<CommentResponse> UpdateAsync(
        Guid commentId,
        UpdateCommentRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid commentId,
        CancellationToken cancellationToken = default);
}