using SharedNote.Application.DTOs.WalletCategories;

namespace SharedNote.Application.Services.WalletCategories;

public interface IWalletCategoryService
{
    Task<List<WalletCategoryResponse>> GetAllAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task<WalletCategoryResponse> CreateAsync(
        Guid walletId,
        CreateWalletCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<WalletCategoryResponse> UpdateAsync(
        Guid walletId,
        Guid categoryId,
        UpdateWalletCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid walletId,
        Guid categoryId,
        CancellationToken cancellationToken = default);
}