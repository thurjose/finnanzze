using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;

namespace Finnanzze.Domain.Sync;

/// <summary>
/// Finds the manual transaction that an imported one stands for, so the two become one (D-068): the imported row
/// stays, with the official data of the bank, and takes the category the user chose.
/// </summary>
public static class ManualMatching
{
    /// <summary>A purchase typed today may reach the bank a day or two later, or earlier, near midnight.</summary>
    public const int MaxDaysApart = 2;

    /// <summary>
    /// A transaction typed by the user that still waits for its pair. Installments never take part: Pluggy brings
    /// each one in its own month, and the purchase would no longer add up.
    /// </summary>
    public static bool IsOpenManual(Transaction transaction) =>
        transaction.ExternalId is null
        && transaction.InstallmentPurchaseId is null
        && transaction.KeptWithoutMatchAt is null;

    /// <summary>A transaction from Pluggy that has not taken the place of a manual one yet.</summary>
    public static bool IsOpenImported(Transaction transaction) =>
        transaction.ExternalId is not null
        && transaction.InstallmentPurchaseId is null
        && transaction.MergedAt is null;

    /// <summary>Same owner and account, the same signed amount, and at most two days apart.</summary>
    public static bool AreCandidates(Transaction manual, Transaction imported) =>
        IsOpenManual(manual)
        && IsOpenImported(imported)
        && manual.UserId == imported.UserId
        && manual.AccountId == imported.AccountId
        && manual.Amount == imported.Amount
        && Math.Abs(manual.Date.DayNumber - imported.Date.DayNumber) <= MaxDaysApart;

    /// <summary>
    /// The pairs that can be merged without asking: the imported transaction has one manual candidate, and that
    /// manual transaction has one candidate among the imported ones. Anything else goes to the review.
    /// </summary>
    public static IReadOnlyList<MergePair> FindAutomatic(
        IReadOnlyCollection<Transaction> manual, IReadOnlyCollection<Transaction> imported)
    {
        var pairs = new List<MergePair>();
        foreach (var candidate in imported)
        {
            var matches = manual.Where(item => AreCandidates(item, candidate)).Take(2).ToList();
            if (matches is [var single] && imported.Count(item => AreCandidates(single, item)) == 1)
            {
                pairs.Add(new MergePair(single, candidate));
            }
        }

        return pairs;
    }

    /// <summary>
    /// Splits the transactions into groups joined by the candidate rule, following chains: if A matches B and B
    /// matches C, the three are one group. Transactions without any candidate are left out.
    /// </summary>
    public static IReadOnlyList<MatchGroup> FindGroups(
        IReadOnlyCollection<Transaction> manual, IReadOnlyCollection<Transaction> imported)
    {
        var groups = new List<MatchGroup>();
        var seenManual = new HashSet<Transaction>();
        var seenImported = new HashSet<Transaction>();

        foreach (var start in manual)
        {
            if (seenManual.Contains(start) || !imported.Any(item => AreCandidates(start, item)))
            {
                continue;
            }

            // A walk through the graph, one side at a time, until no new transaction joins the group
            var groupManual = new List<Transaction> { start };
            var groupImported = new List<Transaction>();
            seenManual.Add(start);
            var pending = new Queue<Transaction>([start]);

            while (pending.TryDequeue(out var current))
            {
                var isManual = current.ExternalId is null;
                var others = isManual
                    ? imported.Where(item => !seenImported.Contains(item) && AreCandidates(current, item))
                    : manual.Where(item => !seenManual.Contains(item) && AreCandidates(item, current));

                foreach (var other in others.ToList())
                {
                    (isManual ? seenImported : seenManual).Add(other);
                    (isManual ? groupImported : groupManual).Add(other);
                    pending.Enqueue(other);
                }
            }

            groups.Add(new MatchGroup(groupManual, groupImported));
        }

        return groups;
    }

    /// <summary>
    /// Makes the imported transaction take the place of the manual one. The caller removes the manual one and
    /// moves it out of a transfer.
    /// </summary>
    /// <returns>The error that kept both unchanged, or null when they were merged.</returns>
    public static DomainError? Merge(Transaction manual, Transaction imported, DateTimeOffset now)
    {
        if (!AreCandidates(manual, imported))
        {
            return ReviewErrors.InvalidMerge;
        }

        imported.MarkMerged(manual.CategoryId, now);
        return null;
    }
}

/// <summary>A manual transaction and the imported one that stands for it.</summary>
public sealed record MergePair(Transaction Manual, Transaction Imported);

/// <summary>Manual and imported transactions of the same account joined by the candidate rule.</summary>
public sealed record MatchGroup(IReadOnlyList<Transaction> Manual, IReadOnlyList<Transaction> Imported);
