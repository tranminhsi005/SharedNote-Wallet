using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface INoteRepository
{
    Task AddAsync(Note note, CancellationToken cancellationToken = default);

    Task<Note?> GetByIdAsync(Guid noteId, CancellationToken cancellationToken = default);

    IQueryable<Note> Query();

    void Remove(Note note);
}