namespace SharedNote.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }

    public string Username { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public string? FullName { get; private set; }

    public string? AvatarUrl { get; private set; }

    public DateOnly? DateOfBirth { get; private set; }

    public string? Address { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public bool IsActive { get; private set; }

    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    public ICollection<Note> Notes { get; private set; } = new List<Note>();

    public ICollection<NoteShare> NoteShares { get; private set; } = new List<NoteShare>();

    public ICollection<Comment> Comments { get; private set; } = new List<Comment>();

    public ICollection<Notification> Notifications { get; private set; } = new List<Notification>();

    public ICollection<AuditLog> AuditLogs { get; private set; } = new List<AuditLog>();

    public ICollection<NoteVersion> NoteVersions { get; private set; } = new List<NoteVersion>();

    public ICollection<Wallet> Wallets { get; private set; } = new List<Wallet>();

    public ICollection<WalletMember> WalletMembers { get; private set; } = new List<WalletMember>();

    public ICollection<WalletTransaction> WalletTransactions { get; private set; } = new List<WalletTransaction>();

    private User()
    {
    }

    public User(
        string username,
        string email,
        string passwordHash)
    {
        Id = Guid.NewGuid();

        Username = username;
        Email = email;
        PasswordHash = passwordHash;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        IsActive = true;
    }

    public void UpdateProfile(
        string? fullName,
        string? avatarUrl,
        DateOnly? dateOfBirth,
        string? address)
    {
        FullName = fullName;
        AvatarUrl = avatarUrl;
        DateOfBirth = dateOfBirth;
        Address = address;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateUsername(string username)
    {
        Username = username;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateEmail(string email)
    {
        Email = email;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdatePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }
}