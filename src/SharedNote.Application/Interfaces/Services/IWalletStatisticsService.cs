using SharedNote.Application.DTOs.Wallets.Statistics;

namespace SharedNote.Application.Interfaces.Services;

public interface IWalletStatisticsService
{
    Task<WalletStatisticsResponse> GetStatisticsAsync(
        Guid walletId,
        GetWalletStatisticsRequest request);

    Task<WalletDashboardResponse> GetDashboardAsync(
        Guid walletId,
        GetWalletStatisticsRequest request);
}