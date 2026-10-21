using FluentValidation;
using SharedNote.Application.DTOs.Wallets.Transactions;
using SharedNote.Domain.Enums;

namespace SharedNote.Application.Validators.Wallets.Transactions;

public class GetWalletTransactionsRequestValidator
    : AbstractValidator<GetWalletTransactionsRequest>
{
    public GetWalletTransactionsRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .WithMessage("PageSize must be greater than 0.");

        RuleFor(x => x.PageSize)
            .LessThanOrEqualTo(100)
            .WithMessage("PageSize cannot exceed 100.");

        RuleFor(x => x.Type)
            .Must(ValidTransactionType)
            .WithMessage("Transaction type is invalid.");

        RuleFor(x => x.FromDate)
            .LessThanOrEqualTo(x => x.ToDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate cannot be greater than ToDate.");

        RuleFor(x => x.MinAmount)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MinAmount.HasValue)
            .WithMessage("MinAmount cannot be negative.");

        RuleFor(x => x.MaxAmount)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MaxAmount.HasValue)
            .WithMessage("MaxAmount cannot be negative.");

        RuleFor(x => x)
            .Must(ValidAmountRange)
            .WithMessage("MinAmount cannot be greater than MaxAmount.");

        RuleFor(x => x.Keyword)
            .MaximumLength(200)
            .When(x => !string.IsNullOrWhiteSpace(x.Keyword))
            .WithMessage("Keyword cannot exceed 200 characters.");

        RuleFor(x => x.SortBy)
            .Must(ValidSortBy)
            .WithMessage(
                "SortBy must be transactionDate, amount or createdAt.");

        RuleFor(x => x.SortDirection)
            .Must(ValidSortDirection)
            .WithMessage(
                "SortDirection must be asc or desc.");
    }

    private bool ValidTransactionType(
        WalletTransactionType? type)
    {
        if (!type.HasValue)
        {
            return true;
        }

        return Enum.IsDefined(
            typeof(WalletTransactionType),
            type.Value);
    }

    private bool ValidAmountRange(
        GetWalletTransactionsRequest request)
    {
        if (!request.MinAmount.HasValue ||
            !request.MaxAmount.HasValue)
        {
            return true;
        }

        return request.MinAmount.Value <=
               request.MaxAmount.Value;
    }

    private bool ValidSortBy(string sortBy)
    {
        return sortBy.Equals(
                   "transactionDate",
                   StringComparison.OrdinalIgnoreCase)
               || sortBy.Equals(
                   "amount",
                   StringComparison.OrdinalIgnoreCase)
               || sortBy.Equals(
                   "createdAt",
                   StringComparison.OrdinalIgnoreCase);
    }

    private bool ValidSortDirection(string sortDirection)
    {
        return sortDirection.Equals(
                   "asc",
                   StringComparison.OrdinalIgnoreCase)
               || sortDirection.Equals(
                   "desc",
                   StringComparison.OrdinalIgnoreCase);
    }
}