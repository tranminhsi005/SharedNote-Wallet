using SharedNote.Application.DTOs.Wallets.Transactions;

namespace SharedNote.Application.Interfaces.Services;

public interface IWalletTransactionService
{
    Task<WalletTransactionResponse> CreateAsync(
        Guid walletId,
        CreateWalletTransactionRequest request);

    Task<WalletTransactionPagedResponse> GetAllAsync(
    Guid walletId,
    GetWalletTransactionsRequest request);

    Task<byte[]> ExportCsvAsync(Guid walletId, GetWalletTransactionsRequest request);

    Task<WalletTransactionResponse> GetByIdAsync(
        Guid walletId,
        Guid transactionId);

    Task<WalletTransactionResponse> UpdateAsync(
        Guid walletId,
        Guid transactionId,
        UpdateWalletTransactionRequest request);

    Task DeleteAsync(
        Guid walletId,
        Guid transactionId);
}
