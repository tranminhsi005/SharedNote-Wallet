using FluentValidation;
using SharedNote.Application.DTOs.Comments;

namespace SharedNote.Application.Validators.Comments;

public sealed class CreateCommentRequestValidator
    : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(5000);
    }
}