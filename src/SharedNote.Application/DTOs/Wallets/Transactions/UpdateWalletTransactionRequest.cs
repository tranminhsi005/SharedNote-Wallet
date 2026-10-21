using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Wallets.Transactions;

public class UpdateWalletTransactionRequest
{
    public WalletTransactionType Type { get; set; }

    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public DateTime TransactionDate { get; set; }
}