using FluentValidation;
using SharedNote.Application.DTOs.Notes;

namespace SharedNote.Application.Validators.Notes;

public sealed class CreateNoteRequestValidator
    : AbstractValidator<CreateNoteRequest>
{
    public CreateNoteRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Content)
            .NotNull()
            .MaximumLength(100000);

        RuleFor(x => x.Color)
            .MaximumLength(20)
            .When(x => x.Color is not null);
    }
}