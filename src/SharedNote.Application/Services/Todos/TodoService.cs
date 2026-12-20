using SharedNote.Application.Authorization;
using SharedNote.Application.Common.Exceptions;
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
        GetCurrentUserId();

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

        var dueDate = NormalizeToUtc(request.DueDate);
        if (dueDate.HasValue && dueDate.Value <= DateTime.UtcNow)
            throw new ConflictException("Hạn công việc phải nằm trong tương lai.");
        if (dueDate.HasValue && note.ExpiresAt.HasValue && dueDate.Value > note.ExpiresAt.Value)
            throw new ConflictException("Hạn công việc không được vượt quá hạn ghi chú.");

        var todo = new Todo(
            noteId,
            request.Title.Trim(),
            NormalizeNullable(request.Description),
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
        GetCurrentUserId();

        await _noteAccessService.EnsureReadAsync(
            noteId,
            cancellationToken);

        var todos =
            await _todoRepository.GetByNoteIdAsync(
                noteId,
                cancellationToken);

        var result =
            new List<TodoResponse>();

        foreach (var todo in todos)
        {
            if (query.IsCompleted.HasValue &&
                todo.IsCompleted != query.IsCompleted.Value)
            {
                continue;
            }

            if (query.Priority.HasValue &&
                todo.Priority != query.Priority.Value)
            {
                continue;
            }

            if (query.IsOverdue.HasValue &&
                todo.IsOverdue() != query.IsOverdue.Value)
            {
                continue;
            }

            result.Add(
                MapToResponse(todo));
        }

        return result;
    }

    public async Task<TodoResponse> GetByIdAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        GetCurrentUserId();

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
        var userId = GetCurrentUserId();
        var todos = await _todoRepository.GetCalendarAsync(userId, query, cancellationToken);
        return todos.Select(MapToResponse).ToList();
    }

    public async Task<TodoResponse> UpdateAsync(
        Guid todoId,
        UpdateTodoRequest request,
        CancellationToken cancellationToken = default)
    {
        GetCurrentUserId();

        var todo =
            await GetTodoAsync(
                todoId,
                cancellationToken);

        await _noteAccessService.EnsureEditAsync(
            todo.NoteId,
            cancellationToken);

        if (todo.Note?.HasRecurringReminder == true && request.DueDate.HasValue)
        {
            throw new ConflictException("Công việc trong ghi chú định kỳ không được có hạn riêng.");
        }

        var dueDate = NormalizeToUtc(request.DueDate);
        var dueDateChanged = dueDate.HasValue &&
                             (!todo.DueDate.HasValue || Math.Abs((dueDate.Value - todo.DueDate.Value).TotalSeconds) > 1);
        if (dueDateChanged && dueDate!.Value <= DateTime.UtcNow)
            throw new ConflictException("Hạn công việc phải nằm trong tương lai.");
        if (dueDate.HasValue && todo.Note?.ExpiresAt.HasValue == true && dueDate.Value > todo.Note.ExpiresAt.Value)
            throw new ConflictException("Hạn công việc không được vượt quá hạn ghi chú.");

        todo.Update(
            request.Title.Trim(),
            NormalizeNullable(request.Description),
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
        GetCurrentUserId();

        var todo =
            await GetTodoAsync(
                todoId,
                cancellationToken);

        await _noteAccessService.EnsureEditAsync(
            todo.NoteId,
            cancellationToken);

        _todoRepository.Remove(todo);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task CompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        GetCurrentUserId();

        var todo =
            await GetTodoAsync(
                todoId,
                cancellationToken);

        await _noteAccessService.EnsureEditAsync(
            todo.NoteId,
            cancellationToken);

        todo.Complete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task UncompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        GetCurrentUserId();

        var todo =
            await GetTodoAsync(
                todoId,
                cancellationToken);

        await _noteAccessService.EnsureEditAsync(
            todo.NoteId,
            cancellationToken);

        todo.Uncomplete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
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

    private Guid GetCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedException(
                "Authentication is required.");
        }

        var userId =
            _currentUserService.UserId;

        if (!userId.HasValue)
        {
            throw new UnauthorizedException(
                "Authentication is invalid.");
        }

        return userId.Value;
    }

    private static string? NormalizeNullable(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static DateTime? NormalizeToUtc(
        DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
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
