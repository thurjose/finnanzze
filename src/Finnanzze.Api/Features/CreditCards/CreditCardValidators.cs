using Finnanzze.Domain.Common;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Transactions;
using FluentValidation;

namespace Finnanzze.Api.Features.CreditCards;

public sealed class SaveCreditCardValidator : AbstractValidator<SaveCreditCardRequest>
{
    public SaveCreditCardValidator()
    {
        RuleFor(request => request.Limit)
            .Must(limit => limit > 0 && Money.IsWholeCents(limit)).WithErrorCode(CreditCardErrors.InvalidLimit.Code);
        RuleFor(request => request.ClosingDay)
            .InclusiveBetween(1, 31).WithErrorCode(CreditCardErrors.InvalidClosingDay.Code);
        RuleFor(request => request.DueDay)
            .Must((request, dueDay) => dueDay is >= 1 and <= 31 && dueDay != request.ClosingDay)
            .WithErrorCode(CreditCardErrors.InvalidDueDay.Code);
    }
}

public sealed class PayBillValidator : AbstractValidator<PayBillRequest>
{
    public PayBillValidator()
    {
        RuleFor(request => request.Amount)
            .Must(amount => amount > 0 && Money.IsWholeCents(amount)).WithErrorCode(TransactionErrors.InvalidAmount.Code);
    }
}
