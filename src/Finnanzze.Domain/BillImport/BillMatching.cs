using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;

namespace Finnanzze.Domain.BillImport;

/// <summary>What a line of the bill is to the transactions the card already has (D-112, D-116).</summary>
public enum BillLineStatus
{
    /// <summary>Nothing matches it: it becomes a new transaction.</summary>
    New = 1,

    /// <summary>One manual transaction matches it and no other line: the line takes its place, with its category.</summary>
    Manual = 2,

    /// <summary>The installment of a purchase already typed: it is confirmed and nothing changes.</summary>
    Installment = 3,

    /// <summary>The same line came in an earlier import: it is left out.</summary>
    Imported = 4,

    /// <summary>More than one manual transaction could be it, or one could be more than one line: it goes to the review.</summary>
    Ambiguous = 5,
}

/// <param name="Status">What happens to the line.</param>
/// <param name="Transaction">The manual transaction or the installment it matches, when there is one.</param>
public sealed record BillMatch(BillLineStatus Status, Transaction? Transaction);

public static class BillMatching
{
    /// <param name="lines">The lines of the bill, in the order printed.</param>
    /// <param name="keys">The id of each line, from <see cref="BillLineKeys"/>.</param>
    /// <param name="knownKeys">The ids already on the card, deleted transactions included, so a deleted one stays out.</param>
    /// <param name="transactions">The transactions of the card that still count.</param>
    /// <param name="installmentCounts">How many installments each purchase of <paramref name="transactions"/> has.</param>
    /// <returns>A match for each line, in the same order.</returns>
    public static IReadOnlyList<BillMatch> Classify(
        IReadOnlyList<BillLine> lines,
        IReadOnlyList<string> keys,
        IReadOnlySet<string> knownKeys,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyDictionary<Guid, int> installmentCounts)
    {
        var manualOf = lines.Select(line => transactions.Where(transaction => IsManualCandidate(transaction, line)).ToList()).ToList();

        // A manual transaction that could be two lines is not assumed to be either of them
        var linesPerManual = manualOf.SelectMany(candidates => candidates).GroupBy(transaction => transaction.Id)
            .ToDictionary(group => group.Key, group => group.Count());

        var takenInstallments = new HashSet<Guid>();
        var matches = new List<BillMatch>(lines.Count);
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            if (knownKeys.Contains(keys[index]))
            {
                matches.Add(new BillMatch(BillLineStatus.Imported, null));
                continue;
            }

            var installment = transactions.FirstOrDefault(transaction => !takenInstallments.Contains(transaction.Id)
                && IsInstallment(transaction, line, installmentCounts));
            if (installment is not null)
            {
                takenInstallments.Add(installment.Id);
                matches.Add(new BillMatch(BillLineStatus.Installment, installment));
                continue;
            }

            var candidates = manualOf[index];
            matches.Add(candidates switch
            {
                [var only] when linesPerManual[only.Id] == 1 => new BillMatch(BillLineStatus.Manual, only),
                [] => new BillMatch(BillLineStatus.New, null),
                _ => new BillMatch(BillLineStatus.Ambiguous, null),
            });
        }

        return matches;
    }

    /// <summary>The same rule as a manual transaction and one from Pluggy (D-068): same amount, up to two days apart.</summary>
    private static bool IsManualCandidate(Transaction transaction, BillLine line) =>
        ManualMatching.IsOpenManual(transaction)
        && transaction.Amount == line.Amount
        && Math.Abs(transaction.Date.DayNumber - line.Date.DayNumber) <= ManualMatching.MaxDaysApart;

    /// <summary>Installment k of n of a purchase typed by the user, with the amount of the line, not yet confirmed.</summary>
    private static bool IsInstallment(Transaction transaction, BillLine line, IReadOnlyDictionary<Guid, int> installmentCounts) =>
        line.InstallmentNumber is { } number
        && transaction.InstallmentPurchaseId is { } purchaseId
        && transaction.ExternalId is null
        && transaction.InstallmentNumber == number
        && installmentCounts.GetValueOrDefault(purchaseId) == line.InstallmentCount
        && transaction.Amount == line.Amount;
}
