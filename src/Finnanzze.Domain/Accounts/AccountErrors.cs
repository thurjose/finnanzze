using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Accounts;

public static class AccountErrors
{
    public static readonly DomainError NotFound = new("account.not_found", DomainErrorKind.NotFound);
    public static readonly DomainError HasTransactions = new("account.has_transactions", DomainErrorKind.Conflict);
    public static readonly DomainError InvalidName = new("account.invalid_name");
    public static readonly DomainError InvalidCurrency = new("account.invalid_currency");
    public static readonly DomainError InvalidOpeningBalance = new("account.invalid_opening_balance");
}
