namespace SharedNote.Application.DTOs.Wallets.Statistics;

public class WalletStatisticsResponse
{
    public decimal CurrentBalance { get; set; }

    public decimal TotalIncome { get; set; }

    public decimal TotalExpense { get; set; }

    public decimal NetChange { get; set; }

    public int TransactionCount { get; set; }
}