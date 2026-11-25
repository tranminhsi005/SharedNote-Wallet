namespace SharedNote.Application.DTOs.Wallets;

using SharedNote.Domain.Enums;

public sealed class WalletResponse
{
    public Guid Id { get; init; }

    public Guid OwnerId { get; init; }

    public WalletMemberRole Role { get; init; }

    public bool CanManage { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string Currency { get; init; } = string.Empty;

    public decimal InitialBalance { get; init; }

    public decimal CurrentBalance { get; init; }

    public bool AllowNegativeBalance { get; init; }
    public decimal? MonthlyBudget { get; init; }

    public string? Description { get; init; }

    public bool IsActive { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}
