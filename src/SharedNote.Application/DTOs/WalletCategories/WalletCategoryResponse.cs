using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.WalletCategories;

public sealed class WalletCategoryResponse
{
    public Guid Id { get; init; }

    public Guid WalletId { get; init; }

    public string Name { get; init; } = string.Empty;

    public WalletCategoryType Type { get; init; }

    public string? Description { get; init; }

    public bool IsActive { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}