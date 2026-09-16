using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Configurations;

public sealed class WalletMemberConfiguration
    : IEntityTypeConfiguration<WalletMember>
{
    public void Configure(
        EntityTypeBuilder<WalletMember> builder)
    {
        builder.ToTable("wallet_members");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.WalletId)
            .IsRequired();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Role)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.JoinedAt)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.WalletId,
            x.UserId
        })
        .IsUnique();

        builder.HasIndex(x => x.WalletId);

        builder.HasIndex(x => x.UserId);

        builder.HasOne<User>()
            .WithMany(x => x.WalletMembers)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}