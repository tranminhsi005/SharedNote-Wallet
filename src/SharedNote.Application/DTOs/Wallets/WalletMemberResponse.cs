using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Wallets;

public sealed class WalletMemberResponse
{
    public Guid UserId { get; init; }

    public string Username { get; init; } = string.Empty;

    public string? FullName { get; init; }

    public WalletMemberRole Role { get; init; }

    public DateTime JoinedAt { get; init; }

    public bool IsActive { get; init; }
}