using SharedNote.Application.Common.Models.Wallets;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IWalletStatisticsRepository
{
    Task<WalletStatisticsData> GetStatisticsAsync(
        Guid walletId,
        DateTime? fromDate,
        DateTime? toDate);
}