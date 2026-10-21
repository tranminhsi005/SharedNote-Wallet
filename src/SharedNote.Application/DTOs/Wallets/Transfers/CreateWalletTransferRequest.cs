namespace SharedNote.Application.DTOs.Wallets.Transfers;

public class CreateWalletTransferRequest
{
    public Guid FromWalletId { get; set; }

    public Guid ToWalletId { get; set; }

    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public DateTime TransferDate { get; set; }
}