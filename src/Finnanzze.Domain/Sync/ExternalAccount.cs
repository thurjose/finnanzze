using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Sync;

public enum ExternalAccountChoice
{
    /// <summary>Seen at Pluggy, waiting for the user to choose (D-113).</summary>
    Pending = 1,
    Linked = 2,
    Ignored = 3,
}

/// <summary>
/// An account that Pluggy returned for a connection. Its transactions are imported only after the user links it
/// to an account of the app, new or existing; an ignored one is never imported (D-113).
/// </summary>
public sealed class ExternalAccount : Entity
{
    public const int NameMaxLength = 80;
    public const int ExternalIdMaxLength = 64;

    // Used by EF Core when it loads an external account from the database
    private ExternalAccount()
    {
    }

    public Guid ConnectionId { get; private set; }

    /// <summary>The account id at Pluggy, which the transactions endpoint asks for.</summary>
    public string ExternalId { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    /// <summary>The kind of account of the app this one maps to, from Pluggy's type and subtype.</summary>
    public AccountType SuggestedType { get; private set; }

    /// <summary>Last 4 digits of the number, to tell two accounts apart on the screen.</summary>
    public string? NumberEnd { get; private set; }

    public string CurrencyCode { get; private set; } = string.Empty;

    public decimal Balance { get; private set; }

    public ExternalAccountChoice Choice { get; private set; } = ExternalAccountChoice.Pending;

    /// <summary>The account of the app that receives the transactions, when linked.</summary>
    public Guid? AccountId { get; private set; }

    /// <summary>Last day a sync read this account, so the next one only asks for the recent weeks.</summary>
    public DateOnly? LastImportedOn { get; private set; }

    public static ExternalAccount Create(
        Guid userId, Guid connectionId, string externalId, string name, AccountType suggestedType,
        string? number, string currencyCode, decimal balance)
    {
        var account = new ExternalAccount
        {
            UserId = userId,
            ConnectionId = connectionId,
            ExternalId = externalId,
            SuggestedType = suggestedType,
        };
        account.Refresh(name, number, currencyCode, balance);
        return account;
    }

    /// <summary>Updates what Pluggy may change between syncs. The choice of the user stays.</summary>
    public void Refresh(string name, string? number, string currencyCode, decimal balance)
    {
        name = name.Trim();
        Name = name.Length > NameMaxLength ? name[..NameMaxLength] : name;
        NumberEnd = EndOf(number);
        CurrencyCode = currencyCode.ToUpperInvariant();
        Balance = balance;
    }

    /// <returns>The error that kept the link unchanged, or null when it was linked.</returns>
    /// <summary>The last 4 characters of the account number, all the app keeps of it.</summary>
    public static string? EndOf(string? number) => number is { Length: > 0 } ? number[^Math.Min(4, number.Length)..] : null;

    /// <summary>Takes the id the same account has in a renewed item (D-061), keeping the user's choice.</summary>
    public void Reattach(string externalId) => ExternalId = externalId;

    public DomainError? LinkTo(Account account)
    {
        if (account.UserId != UserId)
        {
            return SyncErrors.ExternalAccountNotFound;
        }

        if (account.CurrencyCode != CurrencyCode)
        {
            return SyncErrors.CurrencyDoesNotMatch;
        }

        AccountId = account.Id;
        Choice = ExternalAccountChoice.Linked;
        return null;
    }

    public void MarkImported(DateOnly today) => LastImportedOn = today;

    /// <summary>
    /// First day to ask Pluggy for: the whole history on the first import, then 30 days back, which covers late
    /// postings and pending card purchases that settle later.
    /// </summary>
    public DateOnly ImportFrom(DateOnly historyFrom) =>
        LastImportedOn is { } last && last.AddDays(-30) > historyFrom ? last.AddDays(-30) : historyFrom;

    /// <summary>
    /// The account of the app it fed was deleted: it waits for the user to choose again, and a new link brings the
    /// whole history into the new account.
    /// </summary>
    public void Unlink()
    {
        AccountId = null;
        LastImportedOn = null;
        Choice = ExternalAccountChoice.Pending;
    }

    public void Ignore()
    {
        AccountId = null;
        Choice = ExternalAccountChoice.Ignored;
    }

    /// <summary>Maps Pluggy's type and subtype to the kind of account of the app.</summary>
    public static AccountType TypeFor(string type, string? subtype) => (type, subtype) switch
    {
        ("CREDIT", _) => AccountType.CreditCard,
        (_, "SAVINGS_ACCOUNT") => AccountType.Savings,
        _ => AccountType.Checking,
    };
}
