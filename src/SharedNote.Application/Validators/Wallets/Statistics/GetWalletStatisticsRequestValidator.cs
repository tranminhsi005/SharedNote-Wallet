using FluentValidation;
using SharedNote.Application.DTOs.Wallets.Statistics;

namespace SharedNote.Application.Validators.Wallets.Statistics;

public class GetWalletStatisticsRequestValidator
    : AbstractValidator<GetWalletStatisticsRequest>
{
    public GetWalletStatisticsRequestValidator()
    {
        RuleFor(x => x.FromDate)
            .LessThanOrEqualTo(x => x.ToDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate cannot be greater than ToDate.");
    }
}