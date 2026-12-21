using SharedNote.Application.Authorization;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Common.Helpers;
using SharedNote.Application.DTOs.Todos;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Services.Todos;

public sealed class TodoService : ITodoService
{
    private readonly ITodoRepository _todoRepository;
    private readonly INoteRepository _noteRepository;
    private readonly INoteAccessService _noteAccessService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public TodoService(
        ITodoRepository todoRepository,
        INoteRepository noteRepository,
        INoteAccessService noteAccessService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _todoRepository = todoRepository;
        _noteRepository = noteRepository;
        _noteAccessService = noteAccessService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<TodoResponse> CreateAsync(
        Guid noteId,
        CreateTodoRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUserService.GetRequiredUserId();

        await _noteAccessService.EnsureEditAsync(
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

        if (note.HasRecurringReminder && request.DueDate.HasValue)
        {
            throw new ConflictException("Công việc trong ghi chú định kỳ không được có hạn riêng.");
        }

        var dueDate = InputNormalizer.NormalizeToUtc(request.DueDate);
        if (dueDate.HasValue && dueDate.Value <= DateTime.UtcNow)
            throw new ConflictException("Hạn công việc phải nằm trong tương lai.");
        if (dueDate.HasValue && note.ExpiresAt.HasValue && dueDate.Value > note.ExpiresAt.Value)
            throw new ConflictException("Hạn công việc không được vượt quá hạn ghi chú.");

        var todo = new Todo(
            noteId,
            request.Title.Trim(),
            InputNormalizer.NormalizeNullable(request.Description),
            request.Priority,
            dueDate,
            request.Position);

        await _todoRepository.AddAsync(
            todo,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(todo);
    }

    public async Task<List<TodoResponse>> GetByNoteIdAsync(
        Guid noteId,
        TodoQuery query,
        CancellationToken cancellationToken = default)
    {
        _currentUserService.GetRequiredUserId();

        await _noteAccessService.EnsureReadAsync(
            noteId,
            cancellationToken);

        var todos =
            await _todoRepository.GetByNoteIdAsync(
                noteId,
                cancellationToken);

        return todos
            .Where(todo =>
                (!query.IsCompleted.HasValue || todo.IsCompleted == query.IsCompleted.Value) &&
                (!query.Priority.HasValue || todo.Priority == query.Priority.Value) &&
                (!query.IsOverdue.HasValue || todo.IsOverdue() == query.IsOverdue.Value))
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<TodoResponse> GetByIdAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        _currentUserService.GetRequiredUserId();

        var todo =
            await GetTodoAsync(
                todoId,
                cancellationToken);

        await _noteAccessService.EnsureReadAsync(
            todo.NoteId,
            cancellationToken);

        return MapToResponse(todo);
    }

    public async Task<List<TodoResponse>> GetCalendarAsync(
        TodoQuery query,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.GetRequiredUserId();
        var todos = await _todoRepository.GetCalendarAsync(userId, query, cancellationToken);
        return todos.Select(MapToResponse).ToList();
    }

    public async Task<TodoResponse> UpdateAsync(
        Guid todoId,
        UpdateTodoRequest request,
        CancellationToken cancellationToken = default)
    {
        var todo = await GetEditableTodoAsync(todoId, cancellationToken);

        if (todo.Note?.HasRecurringReminder == true && request.DueDate.HasValue)
        {
            throw new ConflictException("Công việc trong ghi chú định kỳ không được có hạn riêng.");
        }

        var dueDate = InputNormalizer.NormalizeToUtc(request.DueDate);
        var dueDateChanged = dueDate.HasValue &&
                             (!todo.DueDate.HasValue || Math.Abs((dueDate.Value - todo.DueDate.Value).TotalSeconds) > 1);
        if (dueDateChanged && dueDate!.Value <= DateTime.UtcNow)
            throw new ConflictException("Hạn công việc phải nằm trong tương lai.");
        if (dueDate.HasValue && todo.Note?.ExpiresAt.HasValue == true && dueDate.Value > todo.Note.ExpiresAt.Value)
            throw new ConflictException("Hạn công việc không được vượt quá hạn ghi chú.");

        todo.Update(
            request.Title.Trim(),
            InputNormalizer.NormalizeNullable(request.Description),
            request.Priority,
            dueDate,
            request.Position);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(todo);
    }

    public async Task DeleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        var todo = await GetEditableTodoAsync(todoId, cancellationToken);

        _todoRepository.Remove(todo);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task CompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        var todo = await GetEditableTodoAsync(todoId, cancellationToken);

        todo.Complete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task UncompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        var todo = await GetEditableTodoAsync(todoId, cancellationToken);

        todo.Uncomplete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<Todo> GetEditableTodoAsync(
        Guid todoId,
        CancellationToken cancellationToken)
    {
        _currentUserService.GetRequiredUserId();

        var todo = await GetTodoAsync(todoId, cancellationToken);

        await _noteAccessService.EnsureEditAsync(todo.NoteId, cancellationToken);

        return todo;
    }

    private async Task<Todo> GetTodoAsync(
        Guid todoId,
        CancellationToken cancellationToken)
    {
        var todo =
            await _todoRepository.GetByIdAsync(
                todoId,
                cancellationToken);

        if (todo is null)
        {
            throw new NotFoundException(
                "Todo was not found.");
        }

        return todo;
    }

    private static TodoResponse MapToResponse(
        Todo todo)
    {
        return new TodoResponse
        {
            Id = todo.Id,
            NoteId = todo.NoteId,
            NoteTitle = todo.Note?.Title ?? string.Empty,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            Priority = todo.Priority,
            DueDate = todo.DueDate,
            Position = todo.Position,
            CompletedAt = todo.CompletedAt,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt,
            IsOverdue = todo.IsOverdue()
        };
    }
}
