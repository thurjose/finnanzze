using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Accounts;

public sealed class Account : Entity
{
    public const int NameMaxLength = 80;
    public const int CurrencyCodeLength = 3;

    // Used by EF Core when it loads an account from the database
    private Account()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public AccountType Type { get; private set; }

    /// <summary>ISO 4217 code, such as BRL. Transactions use the currency of their account.</summary>
    public string CurrencyCode { get; private set; } = string.Empty;

    /// <summary>Balance before the first transaction, since the imported history does not start from zero.</summary>
    public decimal OpeningBalance { get; private set; }

    public static Result<Account> Create(
        Guid userId, string name, AccountType type, string currencyCode, decimal openingBalance)
    {
        currencyCode = currencyCode.ToUpperInvariant();

        if (currencyCode.Length != CurrencyCodeLength || !currencyCode.All(char.IsAsciiLetterUpper))
        {
            return Result.Failure<Account>(AccountErrors.InvalidCurrency);
        }

        var account = new Account { UserId = userId, Type = type, CurrencyCode = currencyCode };

        return account.Update(name, openingBalance) is { } error
            ? Result.Failure<Account>(error)
            : Result.Success(account);
    }

    /// <returns>The error that kept the account unchanged, or null when it was updated.</returns>
    public DomainError? Update(string name, decimal openingBalance)
    {
        name = name.Trim();

        if (name.Length is 0 or > NameMaxLength)
        {
            return AccountErrors.InvalidName;
        }

        if (!Money.IsWholeCents(openingBalance))
        {
            return AccountErrors.InvalidOpeningBalance;
        }

        Name = name;
        OpeningBalance = openingBalance;
        return null;
    }
}
