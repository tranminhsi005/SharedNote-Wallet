using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Models.Notes;

public sealed class NoteListItemData
{
    public Note Note { get; init; } = null!;

    public NotePermission? Permission { get; init; }

    public DateTime? ExpiresAt { get; init; }

    public bool IsExpired { get; init; }

    public DateTime? NextTodoDueDate { get; init; }

    public int TotalTodoCount { get; init; }

    public int CompletedTodoCount { get; init; }
}
