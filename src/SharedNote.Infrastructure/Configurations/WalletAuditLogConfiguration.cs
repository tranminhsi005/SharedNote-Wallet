using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Configurations;

public class WalletAuditLogConfiguration
    : IEntityTypeConfiguration<WalletAuditLog>
{
    public void Configure(EntityTypeBuilder<WalletAuditLog> builder)
    {
        builder.ToTable("wallet_audit_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.EntityType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.OldValue)
            .HasColumnType("jsonb");

        builder.Property(x => x.NewValue)
            .HasColumnType("jsonb");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasIndex(x => x.WalletId);

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => new
        {
            x.EntityType,
            x.EntityId
        });

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => x.Action);

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(x => x.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}