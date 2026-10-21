using FluentValidation;
using SharedNote.Application.DTOs.Wallets.Transfers;

namespace SharedNote.Application.Validators.Wallets.Transfers;

public class CreateWalletTransferRequestValidator
    : AbstractValidator<CreateWalletTransferRequest>
{
    public CreateWalletTransferRequestValidator()
    {
        RuleFor(x => x.FromWalletId)
            .NotEmpty()
            .WithMessage("Source wallet is required.");

        RuleFor(x => x.ToWalletId)
            .NotEmpty()
            .WithMessage("Destination wallet is required.");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .When(x => !string.IsNullOrWhiteSpace(x.Description))
            .WithMessage("Description cannot exceed 1000 characters.");

        RuleFor(x => x.TransferDate)
            .NotEmpty()
            .WithMessage("Transfer date is required.");

        RuleFor(x => x)
            .Must(x => x.FromWalletId != x.ToWalletId)
            .WithMessage("Source and destination wallet must be different.");
    }
}