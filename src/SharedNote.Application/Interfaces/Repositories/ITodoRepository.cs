using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface ITodoRepository
{
    Task AddAsync(
        Todo todo,
        CancellationToken cancellationToken = default);

    Task<Todo?> GetByIdAsync(
        Guid todoId,
        CancellationToken cancellationToken = default);

    Task<List<Todo>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken = default);

    Task<List<Todo>> GetCalendarAsync(
        Guid userId,
        SharedNote.Application.DTOs.Todos.TodoQuery query,
        CancellationToken cancellationToken = default);

    void Remove(Todo todo);
}
