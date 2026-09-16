using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Wallets;

public sealed class AddWalletMemberRequest
{
    public string UsernameOrEmail { get; init; } = string.Empty;

    public WalletMemberRole Role { get; init; } = WalletMemberRole.Viewer;
}