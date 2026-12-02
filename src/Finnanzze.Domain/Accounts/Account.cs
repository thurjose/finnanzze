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
        name = name.Trim();
        currencyCode = currencyCode.ToUpperInvariant();

        if (name.Length is 0 or > NameMaxLength)
        {
            return Result.Failure<Account>(AccountErrors.InvalidName);
        }

        if (currencyCode.Length != CurrencyCodeLength || !currencyCode.All(char.IsAsciiLetterUpper))
        {
            return Result.Failure<Account>(AccountErrors.InvalidCurrency);
        }

        if (!Money.IsWholeCents(openingBalance))
        {
            return Result.Failure<Account>(AccountErrors.InvalidOpeningBalance);
        }

        return Result.Success(new Account
        {
            UserId = userId,
            Name = name,
            Type = type,
            CurrencyCode = currencyCode,
            OpeningBalance = openingBalance,
        });
    }
}
