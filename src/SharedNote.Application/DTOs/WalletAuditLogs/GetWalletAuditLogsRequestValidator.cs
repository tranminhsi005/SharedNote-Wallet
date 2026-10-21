using FluentValidation;

namespace SharedNote.Application.DTOs.WalletAuditLogs;

public class GetWalletAuditLogsRequestValidator
    : AbstractValidator<GetWalletAuditLogsRequest>
{
    public GetWalletAuditLogsRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(x => x.Action)
            .MaximumLength(100);

        RuleFor(x => x.EntityType)
            .MaximumLength(100);

        RuleFor(x => x)
            .Must(x =>
                !x.FromDate.HasValue ||
                !x.ToDate.HasValue ||
                x.FromDate.Value <= x.ToDate.Value)
            .WithMessage(
                "FromDate must be less than or equal to ToDate.");
    }
}