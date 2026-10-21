namespace SharedNote.Domain.Entities;

public class WalletTransfer
{
    public Guid Id { get; private set; }

    public Guid FromWalletId { get; private set; }

    public Guid ToWalletId { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public decimal Amount { get; private set; }

    public string? Description { get; private set; }

    public DateTime TransferDate { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private WalletTransfer()
    {
    }

    public WalletTransfer(
        Guid fromWalletId,
        Guid toWalletId,
        Guid createdByUserId,
        decimal amount,
        string? description,
        DateTime transferDate)
    {
        Id = Guid.NewGuid();
        FromWalletId = fromWalletId;
        ToWalletId = toWalletId;
        CreatedByUserId = createdByUserId;
        Amount = amount;
        Description = description;
        TransferDate = transferDate;
        CreatedAt = DateTime.UtcNow;
    }
}