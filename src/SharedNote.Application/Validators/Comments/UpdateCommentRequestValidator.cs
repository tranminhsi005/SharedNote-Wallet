using FluentValidation;
using SharedNote.Application.DTOs.Comments;

namespace SharedNote.Application.Validators.Comments;

public sealed class UpdateCommentRequestValidator
    : AbstractValidator<UpdateCommentRequest>
{
    public UpdateCommentRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(5000);
    }
}