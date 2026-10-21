using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Wallets.Transactions;

public class GetWalletTransactionsRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public WalletTransactionType? Type { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public decimal? MinAmount { get; set; }

    public decimal? MaxAmount { get; set; }

    public string? Keyword { get; set; }

    public string SortBy { get; set; } = "transactionDate";

    public string SortDirection { get; set; } = "desc";
}