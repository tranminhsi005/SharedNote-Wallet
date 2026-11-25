using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Todos;

public sealed class TodoQuery
{
    public string? Search { get; init; }

    public bool? IsCompleted { get; init; }

    public TodoPriority? Priority { get; init; }

    public bool? IsOverdue { get; init; }

    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }
}
