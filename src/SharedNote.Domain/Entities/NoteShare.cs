using SharedNote.Domain.Enums;
namespace SharedNote.Domain.Entities;

public class NoteShare
{
    public Guid Id { get; private set; }

    public Guid NoteId { get; private set; }

    public Guid UserId { get; private set; }

    public NotePermission Permission { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public Note Note { get; private set; } = null!;

    public User User { get; private set; } = null!;

    private NoteShare()
    {
    }

    public NoteShare(
        Guid noteId,
        Guid userId,
        NotePermission permission)
    {
        Id = Guid.NewGuid();

        NoteId = noteId;
        UserId = userId;
        Permission = permission;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangePermission(NotePermission permission)
    {
        Permission = permission;
        UpdatedAt = DateTime.UtcNow;
    }
}