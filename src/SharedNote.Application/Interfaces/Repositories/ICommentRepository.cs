using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface ICommentRepository
{
    Task AddAsync(
        Comment comment,
        CancellationToken cancellationToken = default);

    Task<Comment?> GetByIdAsync(
        Guid commentId,
        CancellationToken cancellationToken = default);

    Task<List<Comment>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    void Remove(Comment comment);
}