namespace SharedNote.Domain.Entities;

public class Tag
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public ICollection<NoteTag> NoteTags { get; private set; }

    private Tag()
    {
        NoteTags = new List<NoteTag>();
    }

    public Tag(string name)
    {
        Id = Guid.NewGuid();

        Name = name;
        CreatedAt = DateTime.UtcNow;

        NoteTags = new List<NoteTag>();
    }

    public void Rename(string name)
    {
        Name = name;
    }
}