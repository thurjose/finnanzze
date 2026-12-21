using Finnanzze.Domain.Accounts;

namespace Finnanzze.Domain.Sync;

/// <summary>
/// A renewed authorization can bring a new item, whose accounts and transactions have new ids (D-061). These rules
/// find the old record of the same thing by its attributes, so a renewal never duplicates anything.
/// </summary>
public static class Reconciliation
{
    /// <summary>
    /// The old account of the connection that a new Pluggy account is, among the ones Pluggy no longer lists:
    /// same kind, currency and end of the number. Only one possible answer counts; with two, nothing is assumed.
    /// </summary>
    public static ExternalAccount? PreviousAccount(
        IEnumerable<ExternalAccount> missing, AccountType type, string currencyCode, string? numberEnd)
    {
        var matches = missing
            .Where(account => account.SuggestedType == type
                && account.CurrencyCode == currencyCode
                && account.NumberEnd == numberEnd)
            .Take(2)
            .ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    /// <summary>
    /// The old imported transaction that a new one is: same account, amount, day and description, and an id this
    /// import did not bring, which means it came from the old item. Only one possible answer counts.
    /// </summary>
    /// <param name="known">The imported transactions of the account, deleted ones included.</param>
    /// <param name="idsInThisImport">Every id Pluggy returned in this import.</param>
    /// <param name="amount">The signed amount of the new transaction.</param>
    /// <param name="date">The day of the new transaction.</param>
    /// <param name="description">The description of the new transaction, already cleaned.</param>
    public static Transactions.Transaction? PreviousTransaction(
        IEnumerable<Transactions.Transaction> known,
        IReadOnlySet<string> idsInThisImport,
        decimal amount,
        DateOnly date,
        string description)
    {
        var matches = known
            .Where(transaction => transaction.ExternalId is { } id
                && !idsInThisImport.Contains(id)
                && transaction.Amount == amount
                && transaction.Date == date
                && transaction.Description == description)
            .Take(2)
            .ToList();
        return matches.Count == 1 ? matches[0] : null;
    }
}
