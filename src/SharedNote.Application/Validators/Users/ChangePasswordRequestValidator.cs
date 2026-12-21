using FluentValidation;
using SharedNote.Application.DTOs.Users;

namespace SharedNote.Application.Validators.Users;

public sealed class ChangePasswordRequestValidator
    : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.NewPassword).StrongPassword();

        RuleFor(x => x)
            .Must(x => x.CurrentPassword != x.NewPassword)
            .WithMessage(
                "New password must be different from current password.");
    }
}