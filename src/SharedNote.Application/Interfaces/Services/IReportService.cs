using SharedNote.Application.DTOs.Reports;

namespace SharedNote.Application.Interfaces.Services;

/// <summary>Builds scoped read-only analytics across Notes, Todos, Wallets, and Transactions.</summary>
public interface IReportService
{
    Task<OverviewReportResponse> GetOverviewAsync(
        Guid currentUserId,
        OverviewReportQuery query,
        CancellationToken cancellationToken = default);
}
