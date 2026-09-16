using FluentValidation;
using SharedNote.Application.DTOs.Wallets;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Validators.Wallets;

public sealed class AddWalletMemberRequestValidator
    : AbstractValidator<AddWalletMemberRequest>
{
    public AddWalletMemberRequestValidator()
    {
        RuleFor(x => x.UsernameOrEmail)
            .NotEmpty()
            .MaximumLength(255);

        RuleFor(x => x.Role)
            .IsInEnum()
            .Must(role =>
                role != WalletMemberRole.Owner)
            .WithMessage(
                "Owner role cannot be assigned.");
    }
}