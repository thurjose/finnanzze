using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;
using FluentValidation;

namespace Finnanzze.Api.Features.Transactions;

public sealed class CreateTransactionValidator : AbstractValidator<CreateTransactionRequest>
{
    public CreateTransactionValidator()
    {
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).TransactionDescription();
    }
}

public sealed class UpdateTransactionValidator : AbstractValidator<UpdateTransactionRequest>
{
    public UpdateTransactionValidator()
    {
        RuleFor(request => request.Amount).TransactionAmount();
        RuleFor(request => request.Description).TransactionDescription();
    }
}

public sealed class ListTransactionsValidator : AbstractValidator<ListTransactionsRequest>
{
    private const int MaxPage = 10_000;
    private const int MaxPageSize = 100;

    public ListTransactionsValidator()
    {
        RuleFor(request => request.Page).InclusiveBetween(1, MaxPage).WithErrorCode("page.invalid");
        RuleFor(request => request.PageSize).InclusiveBetween(1, MaxPageSize).WithErrorCode("page_size.invalid");
        RuleFor(request => request.To)
            .Must((request, to) => to >= request.From)
            .When(request => request.From is not null && request.To is not null)
            .WithErrorCode("period.invalid");
    }
}

internal static class TransactionRules
{
    public static void TransactionAmount<T>(this IRuleBuilderInitial<T, decimal> rule) =>
        rule.Must(amount => amount != 0 && Money.IsWholeCents(amount))
            .WithErrorCode(TransactionErrors.InvalidAmount.Code);

    public static void TransactionDescription<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Must(description => description.Trim().Length is > 0 and <= Transaction.DescriptionMaxLength)
            .WithErrorCode(TransactionErrors.InvalidDescription.Code);
}
