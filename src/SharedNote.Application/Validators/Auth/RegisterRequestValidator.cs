using FluentValidation;
using SharedNote.Application.DTOs.Auth;

namespace SharedNote.Application.Validators.Auth;

public sealed class RegisterRequestValidator
    : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .MaximumLength(50)
            .Matches("^[a-zA-Z0-9_]+$")
            .WithMessage(
                "Username can only contain letters, numbers and underscore.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);

        RuleFor(x => x.Password).StrongPassword();
    }
}