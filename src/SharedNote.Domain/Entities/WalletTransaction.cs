using SharedNote.Domain.Enums;

namespace SharedNote.Domain.Entities;

public class WalletTransaction
{
    public Guid Id { get; private set; }

    public Guid WalletId { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public WalletTransactionType Type { get; private set; }

    public decimal Amount { get; private set; }

    public string? Description { get; private set; }

    public DateTime TransactionDate { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    private WalletTransaction()
    {
    }

    public WalletTransaction(
        Guid walletId,
        Guid createdByUserId,
        WalletTransactionType type,
        decimal amount,
        string? description,
        DateTime transactionDate)
    {
        Id = Guid.NewGuid();
        WalletId = walletId;
        CreatedByUserId = createdByUserId;
        Type = type;
        Amount = amount;
        Description = description;
        TransactionDate = transactionDate;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(
        WalletTransactionType type,
        decimal amount,
        string? description,
        DateTime transactionDate)
    {
        Type = type;
        Amount = amount;
        Description = description;
        TransactionDate = transactionDate;
        UpdatedAt = DateTime.UtcNow;
    }
}