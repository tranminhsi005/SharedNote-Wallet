using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.WalletCategories;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Domain.Entities;

namespace SharedNote.Application.Services.WalletCategories;

public sealed class WalletCategoryService
    : IWalletCategoryService
{
    private readonly IWalletCategoryRepository _categoryRepository;
    private readonly IWalletAccessService _walletAccessService;
    private readonly IUnitOfWork _unitOfWork;

    public WalletCategoryService(
        IWalletCategoryRepository categoryRepository,
        IWalletAccessService walletAccessService,
        IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _walletAccessService = walletAccessService;
        _unitOfWork = unitOfWork;
    }

    public async Task<List<WalletCategoryResponse>> GetAllAsync(
        Guid walletId,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureReadAsync(
            walletId,
            cancellationToken);

        var categories =
            await _categoryRepository.GetByWalletIdAsync(
                walletId,
                cancellationToken);

        var result =
            new List<WalletCategoryResponse>();

        foreach (var category in categories)
        {
            result.Add(
                MapToResponse(category));
        }

        return result;
    }

    public async Task<WalletCategoryResponse> CreateAsync(
        Guid walletId,
        CreateWalletCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

        var name =
            request.Name.Trim();

        var exists =
            await _categoryRepository.ExistsByNameAsync(
                walletId,
                name,
                cancellationToken);

        if (exists)
        {
            throw new ConflictException(
                "A category with the same name already exists.");
        }

        var category =
            new WalletCategory(
                walletId,
                name,
                request.Type,
                NormalizeNullable(
                    request.Description));

        await _categoryRepository.AddAsync(
            category,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(category);
    }

    public async Task<WalletCategoryResponse> UpdateAsync(
        Guid walletId,
        Guid categoryId,
        UpdateWalletCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

        var category =
            await _categoryRepository.GetByIdAsync(
                categoryId,
                cancellationToken);

        if (category is null ||
            category.WalletId != walletId ||
            !category.IsActive)
        {
            throw new NotFoundException(
                "Wallet category was not found.");
        }

        var name =
            request.Name.Trim();

        if (name != category.Name)
        {
            var exists =
                await _categoryRepository.ExistsByNameAsync(
                    walletId,
                    name,
                    cancellationToken);

            if (exists)
            {
                throw new ConflictException(
                    "A category with the same name already exists.");
            }
        }

        category.Update(
            name,
            request.Type,
            NormalizeNullable(
                request.Description));

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(category);
    }

    public async Task DeleteAsync(
        Guid walletId,
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        await _walletAccessService.EnsureManageAsync(
            walletId,
            cancellationToken);

        var category =
            await _categoryRepository.GetByIdAsync(
                categoryId,
                cancellationToken);

        if (category is null ||
            category.WalletId != walletId ||
            !category.IsActive)
        {
            throw new NotFoundException(
                "Wallet category was not found.");
        }

        category.Deactivate();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private static string? NormalizeNullable(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static WalletCategoryResponse MapToResponse(
        WalletCategory category)
    {
        return new WalletCategoryResponse
        {
            Id = category.Id,
            WalletId = category.WalletId,
            Name = category.Name,
            Type = category.Type,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAt = category.CreatedAt,
            UpdatedAt = category.UpdatedAt
        };
    }
}