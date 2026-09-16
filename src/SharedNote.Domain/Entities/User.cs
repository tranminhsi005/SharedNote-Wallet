using System.Xml.Linq;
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

    public ICollection<RefreshToken> RefreshTokens { get; private set; }

    public ICollection<Note> Notes { get; private set; }

    public ICollection<NoteShare> NoteShares { get; private set; }

    public ICollection<Comment> Comments { get; private set; }

    public ICollection<Notification> Notifications { get; private set; }

    public ICollection<AuditLog> AuditLogs { get; private set; }

    public ICollection<NoteVersion> NoteVersions { get; private set; }

    public ICollection<Wallet> Wallets { get; private set; } = new List<Wallet>();

    public ICollection<WalletMember> WalletMembers { get; private set; } = new List<WalletMember>();

    public ICollection<WalletTransaction> WalletTransactions { get; private set; } = new List<WalletTransaction>();

    private User()
    {
        RefreshTokens = new List<RefreshToken>();
        Notes = new List<Note>();
        NoteShares = new List<NoteShare>();
        Comments = new List<Comment>();
        Notifications = new List<Notification>();
        AuditLogs = new List<AuditLog>();
        NoteVersions = new List<NoteVersion>();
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

        RefreshTokens = new List<RefreshToken>();
        Notes = new List<Note>();
        NoteShares = new List<NoteShare>();
        Comments = new List<Comment>();
        Notifications = new List<Notification>();
        AuditLogs = new List<AuditLog>();
        NoteVersions = new List<NoteVersion>();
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