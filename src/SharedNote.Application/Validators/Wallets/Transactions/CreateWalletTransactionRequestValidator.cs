using FluentValidation;
using SharedNote.Application.DTOs.Wallets.Transactions;

namespace SharedNote.Application.Validators.Wallets.Transactions;

public class CreateWalletTransactionRequestValidator
    : AbstractValidator<CreateWalletTransactionRequest>
{
    public CreateWalletTransactionRequestValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum()
            .WithMessage("Transaction type is invalid.");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .When(x => !string.IsNullOrWhiteSpace(x.Description))
            .WithMessage("Description cannot exceed 1000 characters.");

        RuleFor(x => x.TransactionDate)
            .NotEmpty()
            .WithMessage("Transaction date is required.");
    }
}