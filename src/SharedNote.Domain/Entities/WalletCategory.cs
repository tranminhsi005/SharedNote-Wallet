using SharedNote.Domain.Enums;

namespace SharedNote.Domain.Entities;

public sealed class WalletCategory
{
    public Guid Id { get; private set; }

    public Guid WalletId { get; private set; }

    public string Name { get; private set; }

    public WalletCategoryType Type { get; private set; }

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    private WalletCategory()
    {
        Name = string.Empty;
    }

    public WalletCategory(
        Guid walletId,
        string name,
        WalletCategoryType type,
        string? description)
    {
        Id = Guid.NewGuid();

        WalletId = walletId;

        Name = name;

        Type = type;

        Description = description;

        IsActive = true;

        CreatedAt = DateTime.UtcNow;

        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(
        string name,
        WalletCategoryType type,
        string? description)
    {
        Name = name;

        Type = type;

        Description = description;

        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;

        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;

        UpdatedAt = DateTime.UtcNow;
    }
}