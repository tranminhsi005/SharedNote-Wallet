using SharedNote.Domain.Enums;
namespace SharedNote.Domain.Entities;

public class Todo
{
    public Guid Id { get; private set; }

    public Guid NoteId { get; private set; }

    public string Title { get; private set; } = null!;

    public string? Description { get; private set; }

    public bool IsCompleted { get; private set; }

    public TodoPriority Priority { get; private set; }

    public DateTime? DueDate { get; private set; }

    public int Position { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public Note Note { get; private set; } = null!;

    private Todo()
    {
    }

    public Todo(
        Guid noteId,
        string title,
        string? description,
        TodoPriority priority,
        DateTime? dueDate,
        int position)
    {
        Id = Guid.NewGuid();

        NoteId = noteId;
        Title = title;
        Description = description;
        Priority = priority;
        DueDate = dueDate?.ToUniversalTime();
        Position = position;

        IsCompleted = false;
        CompletedAt = null;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(
        string title,
        string? description,
        TodoPriority priority,
        DateTime? dueDate,
        int position)
    {
        Title = title;
        Description = description;
        Priority = priority;
        DueDate = dueDate?.ToUniversalTime();
        Position = position;

        UpdatedAt = DateTime.UtcNow;
    }

    public void Complete()
    {
        if (IsCompleted)
        {
            return;
        }

        IsCompleted = true;
        CompletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Uncomplete()
    {
        if (!IsCompleted)
        {
            return;
        }

        IsCompleted = false;
        CompletedAt = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsOverdue()
    {
        return !IsCompleted
               && DueDate.HasValue
               && DueDate.Value < DateTime.UtcNow;
    }
}