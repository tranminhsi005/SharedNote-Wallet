namespace SharedNote.Application.DTOs.Wallets.Statistics;

public class WalletStatisticsResponse
{
    public decimal CurrentBalance { get; set; }

    public decimal TotalIncome { get; set; }

    public decimal TotalExpense { get; set; }

    public int TransactionCount { get; set; }

    public List<MonthlyWalletStatisticsResponse> Monthly { get; set; } = new();
}

public class MonthlyWalletStatisticsResponse
{
    public string Month { get; set; } = string.Empty;
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}
