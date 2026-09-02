namespace SharedNote.Domain.Entities;

public class NoteTag
{
    public Guid NoteId { get; private set; }

    public Guid TagId { get; private set; }

    public Note Note { get; private set; } = null!;

    public Tag Tag { get; private set; } = null!;

    private NoteTag()
    {
    }

    public NoteTag(
        Guid noteId,
        Guid tagId)
    {
        NoteId = noteId;
        TagId = tagId;
    }
}