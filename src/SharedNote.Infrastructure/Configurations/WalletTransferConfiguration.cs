using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Data.Configurations;

public class WalletTransferConfiguration
    : IEntityTypeConfiguration<WalletTransfer>
{
    public void Configure(
        EntityTypeBuilder<WalletTransfer> builder)
    {
        builder.ToTable("wallet_transfers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.TransferDate)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasIndex(x => x.FromWalletId);

        builder.HasIndex(x => x.ToWalletId);

        builder.HasIndex(x => x.CreatedByUserId);

        builder.HasIndex(x => x.TransferDate);

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(x => x.FromWalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(x => x.ToWalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}