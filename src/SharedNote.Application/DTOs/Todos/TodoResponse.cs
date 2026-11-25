using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Todos;

public sealed class TodoResponse
{
    public Guid Id { get; init; }

    public Guid NoteId { get; init; }

    public string NoteTitle { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool IsCompleted { get; init; }

    public TodoPriority Priority { get; init; }

    public DateTime? DueDate { get; init; }

    public int Position { get; init; }

    public DateTime? CompletedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public bool IsOverdue { get; init; }
}
