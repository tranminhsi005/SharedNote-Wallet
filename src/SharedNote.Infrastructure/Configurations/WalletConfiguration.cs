using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Configurations;

public sealed class WalletConfiguration
    : IEntityTypeConfiguration<Wallet>
{
    public void Configure(
        EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("wallets");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.OwnerId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(x => x.InitialBalance)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(x => x.CurrentBalance)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.MonthlyBudget)
            .HasPrecision(19, 4);

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.AllowNegativeBalance)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.Property(x => x.Version)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasIndex(x => x.OwnerId);

        builder.HasIndex(x => x.IsActive);

        builder.HasOne<User>()
            .WithMany(x => x.Wallets)
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany<WalletMember>()
            .WithOne()
            .HasForeignKey(x => x.WalletId)
            .OnDelete(DeleteBehavior.Cascade);


        builder.HasMany<WalletTransaction>()
            .WithOne()
            .HasForeignKey(x => x.WalletId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
