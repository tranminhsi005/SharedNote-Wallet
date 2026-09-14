using FluentValidation;
using SharedNote.Application.DTOs.Sharing;

namespace SharedNote.Application.Validators.Sharing;

public sealed class ShareNoteRequestValidator
    : AbstractValidator<ShareNoteRequest>
{
    public ShareNoteRequestValidator()
    {
        RuleFor(x => x.UsernameOrEmail)
            .NotEmpty()
            .MaximumLength(255);

        RuleFor(x => x.Permission)
            .IsInEnum();
    }
}