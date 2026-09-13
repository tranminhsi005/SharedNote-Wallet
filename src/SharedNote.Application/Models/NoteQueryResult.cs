using SharedNote.Domain.Entities;

namespace SharedNote.Application.Models.Notes;

public sealed class NoteQueryResult
{
    public IReadOnlyList<Note> Items { get; init; } = Array.Empty<Note>();

    public int TotalItems { get; init; }
}