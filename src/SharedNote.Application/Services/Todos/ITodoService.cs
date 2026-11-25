using SharedNote.Application.DTOs.Todos;

namespace SharedNote.Application.Services.Todos;

public interface ITodoService
{
    Task<TodoResponse> CreateAsync(
        Guid noteId,
        CreateTodoRequest request,
        CancellationToken cancellationToken = default);

    Task<List<TodoResponse>> GetByNoteIdAsync(
        Guid noteId,
        TodoQuery query,
        CancellationToken cancellationToken = default);

    Task<List<TodoResponse>> GetCalendarAsync(
        TodoQuery query,
        CancellationToken cancellationToken = default);

    Task<TodoResponse> GetByIdAsync(
        Guid todoId,
        CancellationToken cancellationToken = default);

    Task<TodoResponse> UpdateAsync(
        Guid todoId,
        UpdateTodoRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default);

    Task CompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default);

    Task UncompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default);
}
