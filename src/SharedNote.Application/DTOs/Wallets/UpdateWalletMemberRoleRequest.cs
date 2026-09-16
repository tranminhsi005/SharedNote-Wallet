using SharedNote.Domain.Enums;

namespace SharedNote.Application.DTOs.Wallets;

public sealed class UpdateWalletMemberRoleRequest
{
    public WalletMemberRole Role { get; init; }
}