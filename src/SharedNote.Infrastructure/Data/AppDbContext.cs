using Microsoft.EntityFrameworkCore;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Note> Notes => Set<Note>();

    public DbSet<Todo> Todos => Set<Todo>();

    public DbSet<NoteShare> NoteShares => Set<NoteShare>();

    public DbSet<Comment> Comments => Set<Comment>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<NoteTag> NoteTags => Set<NoteTag>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<NoteVersion> NoteVersions => Set<NoteVersion>();

    public DbSet<Wallet> Wallets => Set<Wallet>();

    public DbSet<WalletMember> WalletMembers => Set<WalletMember>();

    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();

    public DbSet<WalletTransfer> WalletTransfers => Set<WalletTransfer>();

    public DbSet<WalletAuditLog> WalletAuditLogs => Set<WalletAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);
    }
}
