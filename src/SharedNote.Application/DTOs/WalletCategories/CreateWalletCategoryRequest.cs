using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.WalletCategories;

public sealed class CreateWalletCategoryRequest
{
    public string Name { get; init; } = string.Empty;

    public WalletCategoryType Type { get; init; }

    public string? Description { get; init; }
}