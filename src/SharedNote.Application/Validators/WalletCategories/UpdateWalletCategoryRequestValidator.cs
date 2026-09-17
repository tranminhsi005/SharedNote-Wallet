using FluentValidation;
using SharedNote.Application.DTOs.WalletCategories;

namespace SharedNote.Application.Validators.WalletCategories;

public sealed class UpdateWalletCategoryRequestValidator
    : AbstractValidator<UpdateWalletCategoryRequest>
{
    public UpdateWalletCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Type)
            .IsInEnum();

        RuleFor(x => x.Description)
            .MaximumLength(500)
            .When(x => x.Description is not null);
    }
}