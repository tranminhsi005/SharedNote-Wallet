using SharedNote.Domain.Enums;

namespace SharedNote.Domain.Entities;

public sealed class WalletMember
{
    public Guid Id { get; private set; }

    public Guid WalletId { get; private set; }

    public Guid UserId { get; private set; }

    public WalletMemberRole Role { get; private set; }

    public DateTime JoinedAt { get; private set; }

    public bool IsActive { get; private set; }

    private WalletMember()
    {
    }

    public WalletMember(
        Guid walletId,
        Guid userId,
        WalletMemberRole role)
    {
        Id = Guid.NewGuid();

        WalletId = walletId;

        UserId = userId;

        Role = role;

        JoinedAt = DateTime.UtcNow;

        IsActive = true;
    }

    public void ChangeRole(
        WalletMemberRole role)
    {
        Role = role;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }
}