using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Wallets.Transactions;

public class WalletTransactionResponse
{
    public Guid Id { get; set; }

    public Guid WalletId { get; set; }

    public Guid CreatedByUserId { get; set; }

    public string? CreatedByName { get; set; }

    public WalletTransactionType Type { get; set; }

    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public DateTime TransactionDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
