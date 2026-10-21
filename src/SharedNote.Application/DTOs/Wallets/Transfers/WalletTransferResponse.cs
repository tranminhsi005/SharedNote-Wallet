namespace SharedNote.Application.DTOs.Wallets.Transfers;

public class WalletTransferResponse
{
    public Guid Id { get; set; }

    public Guid FromWalletId { get; set; }

    public Guid ToWalletId { get; set; }

    public string? FromWalletName { get; set; }

    public string? ToWalletName { get; set; }

    public Guid CreatedByUserId { get; set; }

    public string? CreatedByName { get; set; }

    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public DateTime TransferDate { get; set; }

    public DateTime CreatedAt { get; set; }
}
