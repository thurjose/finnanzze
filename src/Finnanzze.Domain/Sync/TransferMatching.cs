using Finnanzze.Domain.Transactions;

namespace Finnanzze.Domain.Sync;

/// <summary>
/// Finds pairs that look like a transfer between own accounts, for the user to confirm (D-011): the money that
/// leaves one account and enters another with the same amount, close in date (D-066).
/// </summary>
public static class TransferMatching
{
    /// <summary>Covers a TED, which may take a working day, and a posting that comes late.</summary>
    public const int MaxDaysApart = 3;

    /// <summary>
    /// The outgoing side is negative and the incoming one has the opposite amount, in other accounts of the same
    /// currency, at most three days apart, and neither is an installment. At least one side came from Pluggy: two manual transactions are left to
    /// the user, who could have marked them as a transfer when typing.
    /// </summary>
    public static bool IsPair(TransferCandidate outgoing, TransferCandidate incoming)
    {
        var (from, to) = (outgoing.Transaction, incoming.Transaction);

        return from.Amount < 0
            && to.Amount == -from.Amount
            && from.UserId == to.UserId
            && from.AccountId != to.AccountId
            && string.Equals(outgoing.CurrencyCode, incoming.CurrencyCode, StringComparison.Ordinal)
            && Math.Abs(from.Date.DayNumber - to.Date.DayNumber) <= MaxDaysApart
            && (from.ExternalId is not null || to.ExternalId is not null)

            // An installment is a purchase split by the card, never money moved between own accounts (D-114)
            && from.InstallmentPurchaseId is null && to.InstallmentPurchaseId is null;
    }

    /// <summary>
    /// Every possible pair, so that with more than one candidate all of them show (D-066). The caller passes only
    /// transactions outside a transfer.
    /// </summary>
    /// <param name="candidates">The transactions to compare, with the currency of their accounts.</param>
    /// <param name="dismissed">Pairs, as outgoing and incoming ids, that the user said are not a transfer.</param>
    public static IReadOnlyList<TransferPair> FindPairs(
        IReadOnlyCollection<TransferCandidate> candidates, IReadOnlySet<(Guid OutgoingId, Guid IncomingId)> dismissed)
    {
        var pairs = new List<TransferPair>();

        // Only transactions of the same size can pair, so each group is compared on its own
        foreach (var group in candidates.GroupBy(candidate => Math.Abs(candidate.Transaction.Amount)))
        {
            var incoming = group.Where(candidate => candidate.Transaction.Amount > 0).ToList();
            foreach (var outgoing in group.Where(candidate => candidate.Transaction.Amount < 0))
            {
                pairs.AddRange(incoming
                    .Where(item => IsPair(outgoing, item))
                    .Where(item => !dismissed.Contains((outgoing.Transaction.Id, item.Transaction.Id)))
                    .Select(item => new TransferPair(outgoing.Transaction, item.Transaction)));
            }
        }

        return pairs;
    }
}

/// <summary>A transaction that may be a side of a transfer, with the currency of its account.</summary>
public sealed record TransferCandidate(Transaction Transaction, string CurrencyCode);

/// <summary>A likely transfer between own accounts.</summary>
public sealed record TransferPair(Transaction Outgoing, Transaction Incoming);
