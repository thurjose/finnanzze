using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Common;
using FluentValidation;

namespace Finnanzze.Api.Features.Accounts;

public sealed class CreateAccountValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountValidator()
    {
        RuleFor(request => request.Name).AccountName();
        RuleFor(request => request.CurrencyCode)
            .Matches("^[A-Za-z]{3}$").WithErrorCode(AccountErrors.InvalidCurrency.Code);
        RuleFor(request => request.OpeningBalance).OpeningBalance();
    }
}

public sealed class UpdateAccountValidator : AbstractValidator<UpdateAccountRequest>
{
    public UpdateAccountValidator()
    {
        RuleFor(request => request.Name).AccountName();
        RuleFor(request => request.OpeningBalance).OpeningBalance();
    }
}

internal static class AccountRules
{
    public static void AccountName<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Must(name => name.Trim().Length is > 0 and <= Account.NameMaxLength)
            .WithErrorCode(AccountErrors.InvalidName.Code);

    public static void OpeningBalance<T>(this IRuleBuilderInitial<T, decimal> rule) =>
        rule.Must(Money.IsWholeCents).WithErrorCode(AccountErrors.InvalidOpeningBalance.Code);
}
