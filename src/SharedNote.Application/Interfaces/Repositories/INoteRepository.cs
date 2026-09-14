using SharedNote.Application.Models;
using SharedNote.Application.Models.Notes;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface INoteRepository
{
    Task AddAsync(
        Note note,
        CancellationToken cancellationToken = default);

    Task<Note?> GetByIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task<NoteQueryResult> SearchAsync(
        NoteFilter filter,
        CancellationToken cancellationToken = default);

    Task<List<Note>> GetTrashAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);

    void Remove(Note note);
}