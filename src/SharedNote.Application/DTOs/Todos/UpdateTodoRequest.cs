using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Todos;

public sealed class UpdateTodoRequest
{
    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public TodoPriority Priority { get; init; }

    public DateTime? DueDate { get; init; }

    public int Position { get; init; }
}