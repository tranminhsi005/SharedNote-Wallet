namespace SharedNote.Application.DTOs.Wallets;

public sealed class CreateWalletRequest
{
    public string Name { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string Currency { get; init; } = string.Empty;

    public decimal InitialBalance { get; init; }

    public bool AllowNegativeBalance { get; init; }

    public string? Description { get; init; }
    public decimal? MonthlyBudget { get; init; }
}
