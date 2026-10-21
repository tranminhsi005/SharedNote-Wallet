namespace SharedNote.Application.DTOs.Wallets.Statistics;

public class GetWalletStatisticsRequest
{
    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }
}