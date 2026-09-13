using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Todos;

public sealed class TodoQuery
{
    public bool? IsCompleted { get; init; }

    public TodoPriority? Priority { get; init; }

    public bool? IsOverdue { get; init; }
}