using FluentValidation;
using SharedNote.Application.DTOs.Todos;

namespace SharedNote.Application.Validators.Todos;

public sealed class UpdateTodoRequestValidator
    : AbstractValidator<UpdateTodoRequest>
{
    public UpdateTodoRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(2000)
            .When(x => x.Description is not null);

        RuleFor(x => x.Priority)
            .IsInEnum();

        RuleFor(x => x.Position)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.DueDate)
            .Must(date =>
                date is null ||
                date.Value.Kind == DateTimeKind.Utc ||
                date.Value.Kind == DateTimeKind.Local)
            .WithMessage(
                "DueDate must contain a valid date.");
    }
}