using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface INoteShareRepository
{
    Task<NoteShare?> GetAsync(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<NoteShare>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        NoteShare share,
        CancellationToken cancellationToken = default);

    void Remove(NoteShare share);
}