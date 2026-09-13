using FluentValidation;
using SharedNote.Application.DTOs.Users;

namespace SharedNote.Application.Validators.Users;

public sealed class UpdateProfileRequestValidator
    : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName)
            .MaximumLength(150)
            .When(x => x.FullName is not null);

        RuleFor(x => x.AvatarUrl)
            .MaximumLength(500)
            .When(x => x.AvatarUrl is not null);

        RuleFor(x => x.Address)
            .MaximumLength(500)
            .When(x => x.Address is not null);

        RuleFor(x => x.DateOfBirth)
            .Must(date =>
                date is null ||
                date.Value <= DateOnly.FromDateTime(
                    DateTime.UtcNow))
            .WithMessage(
                "Date of birth cannot be in the future.");
    }
}