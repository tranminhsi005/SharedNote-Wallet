namespace SharedNote.Domain.Entities;

public class Note
{
    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Title { get; private set; } = null!;

    public string Content { get; private set; } = null!;

    public string? Color { get; private set; }

    public bool IsPinned { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? ExpiresAt { get; private set; }

    public bool HasRecurringReminder { get; private set; }
    public string? RecurrenceUnit { get; private set; }
    public int? RecurrenceInterval { get; private set; }
    public DateTime? RecurrenceAt { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public long Version { get; private set; }

    public User Owner { get; private set; } = null!;

    public ICollection<Todo> Todos { get; private set; }

    public ICollection<NoteShare> Shares { get; private set; }

    public ICollection<Comment> Comments { get; private set; }

    public ICollection<NoteTag> NoteTags { get; private set; }

    public ICollection<NoteVersion> Versions { get; private set; }

    private Note()
    {
        Todos = new List<Todo>();
        Shares = new List<NoteShare>();
        Comments = new List<Comment>();
        NoteTags = new List<NoteTag>();
        Versions = new List<NoteVersion>();
    }

    public Note(
        Guid ownerId,
        string title,
        string content,
        string? color,
        DateTime? expiresAt = null,
        bool hasRecurringReminder = false,
        string? recurrenceUnit = null,
        int? recurrenceInterval = null,
        DateTime? recurrenceAt = null)
    {
        Id = Guid.NewGuid();

        OwnerId = ownerId;
        Title = title;
        Content = content;
        Color = color;

        IsPinned = false;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt?.ToUniversalTime();
        HasRecurringReminder = hasRecurringReminder;
        RecurrenceUnit = recurrenceUnit;
        RecurrenceInterval = recurrenceInterval;
        RecurrenceAt = recurrenceAt?.ToUniversalTime();

        Version = 1;

        Todos = new List<Todo>();
        Shares = new List<NoteShare>();
        Comments = new List<Comment>();
        NoteTags = new List<NoteTag>();
        Versions = new List<NoteVersion>();
    }

    public void Update(
        string title,
        string content,
        string? color,
        DateTime? expiresAt = null,
        bool hasRecurringReminder = false,
        string? recurrenceUnit = null,
        int? recurrenceInterval = null,
        DateTime? recurrenceAt = null)
    {
        Title = title;
        Content = content;
        Color = color;

        UpdatedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt?.ToUniversalTime();
        HasRecurringReminder = hasRecurringReminder;
        RecurrenceUnit = recurrenceUnit;
        RecurrenceInterval = recurrenceInterval;
        RecurrenceAt = recurrenceAt?.ToUniversalTime();
    }

    public void Pin()
    {
        IsPinned = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Unpin()
    {
        IsPinned = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        if (DeletedAt.HasValue)
        {
            return;
        }

        DeletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Restore()
    {
        DeletedAt = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsDeleted()
    {
        return DeletedAt.HasValue;
    }

    public void IncreaseVersion()
    {
        Version++;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ScheduleNextReminder()
    {
        if (!HasRecurringReminder || !RecurrenceAt.HasValue || !RecurrenceInterval.HasValue)
            return;

        RecurrenceAt = RecurrenceUnit?.ToLowerInvariant() switch
        {
            "month" => RecurrenceAt.Value.AddMonths(RecurrenceInterval.Value),
            "year" => RecurrenceAt.Value.AddYears(RecurrenceInterval.Value),
            _ => RecurrenceAt.Value.AddDays(RecurrenceInterval.Value)
        };
        UpdatedAt = DateTime.UtcNow;
    }
}
