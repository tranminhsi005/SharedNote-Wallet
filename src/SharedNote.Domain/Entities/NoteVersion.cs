namespace SharedNote.Domain.Entities;

public class NoteVersion
{
    public Guid Id { get; private set; }

    public Guid NoteId { get; private set; }

    public int VersionNumber { get; private set; }

    public string Title { get; private set; } = null!;

    public string Content { get; private set; } = null!;

    public Guid CreatedBy { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public Note Note { get; private set; } = null!;

    public User CreatedByUser { get; private set; } = null!;

    private NoteVersion()
    {
    }

    public NoteVersion(
        Guid noteId,
        int versionNumber,
        string title,
        string content,
        Guid createdBy)
    {
        Id = Guid.NewGuid();

        NoteId = noteId;
        VersionNumber = versionNumber;
        Title = title;
        Content = content;
        CreatedBy = createdBy;

        CreatedAt = DateTime.UtcNow;
    }
}