namespace SharedNote.Application.Common.Models.Wallets;

public class WalletStatisticsData
{
    public decimal TotalIncome { get; set; }

    public decimal TotalExpense { get; set; }

    public int TransactionCount { get; set; }

    public List<MonthlyWalletStatisticsData> Monthly { get; set; } = new();
}

public class MonthlyWalletStatisticsData
{
    public string Month { get; set; } = string.Empty;
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}
