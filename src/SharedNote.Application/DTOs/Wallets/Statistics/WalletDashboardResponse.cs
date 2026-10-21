namespace SharedNote.Application.DTOs.Wallets.Statistics;

public class WalletDashboardResponse
{
    public Guid WalletId { get; set; }

    public string WalletName { get; set; } = string.Empty;

    public string Currency { get; set; } = string.Empty;

    public WalletStatisticsResponse Statistics { get; set; } = new();
}