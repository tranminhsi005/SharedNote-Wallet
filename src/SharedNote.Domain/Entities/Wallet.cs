namespace SharedNote.Domain.Entities;

public sealed class Wallet
{
    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; }

    public string Type { get; private set; }

    public string Currency { get; private set; }

    public decimal InitialBalance { get; private set; }

    public decimal CurrentBalance { get; private set; }

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    public bool AllowNegativeBalance { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    private Wallet()
    {
        Name = string.Empty;
        Type = string.Empty;
        Currency = string.Empty;
    }

    public Wallet(
    Guid ownerId,
    string name,
    string type,
    string currency,
    decimal initialBalance,
    bool allowNegativeBalance,
    string? description)
    {
        Id = Guid.NewGuid();

        OwnerId = ownerId;

        Name = name;

        Type = type;

        Currency = currency;

        InitialBalance = initialBalance;

        CurrentBalance = initialBalance;

        AllowNegativeBalance = allowNegativeBalance;

        Description = description;

        IsActive = true;

        CreatedAt = DateTime.UtcNow;

        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(
    string name,
    string type,
    string currency,
    bool allowNegativeBalance,
    string? description)
    {
        Name = name;

        Type = type;

        Currency = currency;

        AllowNegativeBalance = allowNegativeBalance;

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