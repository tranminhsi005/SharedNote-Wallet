using SharedNote.Domain.Enums;

namespace SharedNote.Application.Models.Notes;

public sealed class NoteQueryResult
{
    public IReadOnlyList<NoteListItemData> Items { get; init; }
        = Array.Empty<NoteListItemData>();

    public int TotalItems { get; init; }
}