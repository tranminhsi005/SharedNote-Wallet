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
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public TodoService(
        ITodoRepository todoRepository,
        INoteRepository noteRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _todoRepository = todoRepository;
        _noteRepository = noteRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<TodoResponse> CreateAsync(
        Guid noteId,
        CreateTodoRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        await GetOwnedActiveNoteAsync(
            noteId,
            userId,
            cancellationToken);

        var todo = new Todo(
            noteId,
            request.Title.Trim(),
            NormalizeNullable(request.Description),
            request.Priority,
            NormalizeToUtc(request.DueDate),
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
        var userId = GetCurrentUserId();

        await GetOwnedActiveNoteAsync(
            noteId,
            userId,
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
        var userId = GetCurrentUserId();

        var todo =
            await GetOwnedTodoAsync(
                todoId,
                userId,
                cancellationToken);

        return MapToResponse(todo);
    }

    public async Task<TodoResponse> UpdateAsync(
        Guid todoId,
        UpdateTodoRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var todo =
            await GetOwnedTodoAsync(
                todoId,
                userId,
                cancellationToken);

        todo.Update(
            request.Title.Trim(),
            NormalizeNullable(request.Description),
            request.Priority,
            NormalizeToUtc(request.DueDate),
            request.Position);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(todo);
    }

    public async Task DeleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var todo =
            await GetOwnedTodoAsync(
                todoId,
                userId,
                cancellationToken);

        _todoRepository.Remove(todo);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task CompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var todo =
            await GetOwnedTodoAsync(
                todoId,
                userId,
                cancellationToken);

        todo.Complete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    public async Task UncompleteAsync(
        Guid todoId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var todo =
            await GetOwnedTodoAsync(
                todoId,
                userId,
                cancellationToken);

        todo.Uncomplete();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<Note> GetOwnedActiveNoteAsync(
        Guid noteId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var note =
            await _noteRepository.GetByIdAsync(
                noteId,
                cancellationToken);

        if (note is null ||
            note.OwnerId != userId)
        {
            throw new NotFoundException(
                "Note was not found.");
        }

        if (note.DeletedAt.HasValue)
        {
            throw new ConflictException(
                "Cannot access Todo of a deleted note.");
        }

        return note;
    }

    private async Task<Todo> GetOwnedTodoAsync(
        Guid todoId,
        Guid userId,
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

        var note =
            await _noteRepository.GetByIdAsync(
                todo.NoteId,
                cancellationToken);

        if (note is null ||
            note.OwnerId != userId)
        {
            throw new NotFoundException(
                "Todo was not found.");
        }

        if (note.DeletedAt.HasValue)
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

        if (value.Value.Kind == DateTimeKind.Utc)
        {
            return value.Value;
        }

        return value.Value.ToUniversalTime();
    }

    private static TodoResponse MapToResponse(
        Todo todo)
    {
        return new TodoResponse
        {
            Id = todo.Id,
            NoteId = todo.NoteId,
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