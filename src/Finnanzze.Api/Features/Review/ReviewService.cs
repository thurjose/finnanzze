using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Review;

/// <summary>
/// The review (D-113), worked out from the transactions on each request instead of stored (D-114), and the
/// answers of the user to it. Every query goes through the owner filter of the context (D-104).
/// </summary>
public sealed class ReviewService(
    FinnanzzeDbContext db, ICurrentUser currentUser, TransactionMerger merger, TimeProvider timeProvider)
{
    /// <summary>A manual transaction of a synced account counts as without a pair only after these days.</summary>
    public const int UnmatchedAfterDays = 5;

    public async Task<ReviewResponse> GetAsync(CancellationToken cancellationToken)
    {
        var accounts = await db.Accounts.AsNoTracking().ToDictionaryAsync(account => account.Id, cancellationToken);

        var transfers = await FindTransfersAsync(accounts, cancellationToken);
        var groups = await FindGroupsAsync(cancellationToken);

        var inGroups = groups.SelectMany(group => group.Manual).Select(transaction => transaction.Id).ToHashSet();
        var unmatched = (await FindUnmatchedAsync(cancellationToken))
            .Where(transaction => !inGroups.Contains(transaction.Id));

        // Each transaction shows in one place only: a transfer suggestion or an ambiguous group come first
        var inSuggestions = transfers.SelectMany(pair => new[] { pair.Outgoing.Id, pair.Incoming.Id })
            .Concat(groups.SelectMany(group => group.Imported).Select(transaction => transaction.Id))
            .ToHashSet();
        var uncategorized = (await FindUncategorizedAsync(cancellationToken))
            .Where(transaction => !inSuggestions.Contains(transaction.Id));

        ReviewTransaction ToItem(Transaction transaction) => ToReview(transaction, accounts[transaction.AccountId]);

        var response = new ReviewResponse(
            [.. Newest(uncategorized).Select(ToItem)],
            [.. transfers
                .OrderByDescending(pair => Max(pair.Outgoing.Date, pair.Incoming.Date))
                .ThenByDescending(pair => pair.Outgoing.Id)
                .ThenByDescending(pair => pair.Incoming.Id)
                .Select(pair => new TransferSuggestion(
                    ToItem(pair.Outgoing), ToItem(pair.Incoming), pair.Outgoing.SamePerson || pair.Incoming.SamePerson))],
            [.. groups
                .OrderByDescending(group => group.Manual.Concat(group.Imported).Max(transaction => transaction.Date))
                .ThenByDescending(group => group.Manual[0].Id)
                .Select(group => new AmbiguousMatch(
                    [.. Newest(group.Imported).Select(ToItem)], [.. Newest(group.Manual).Select(ToItem)]))],
            [.. Newest(unmatched).Select(ToItem)],
            0);

        return response with
        {
            Count = response.Uncategorized.Count + response.Transfers.Count + response.Ambiguous.Count + response.Unmatched.Count,
        };
    }

    /// <summary>Merges a pair the user picked in the review, with the same rule as the import (D-068).</summary>
    /// <returns>The error that prevented it, or null when the two became one.</returns>
    public async Task<DomainError?> MergeAsync(MergeRequest request, CancellationToken cancellationToken)
    {
        Guid[] ids = [request.ManualId, request.ImportedId];
        var transactions = await db.Transactions.Where(transaction => ids.Contains(transaction.Id))
            .ToDictionaryAsync(transaction => transaction.Id, cancellationToken);

        if (!transactions.TryGetValue(request.ManualId, out var manual)
            || !transactions.TryGetValue(request.ImportedId, out var imported))
        {
            return TransactionErrors.NotFound;
        }

        if (await merger.MergeAsync(manual, imported, cancellationToken) is { } error)
        {
            return error;
        }

        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    /// <summary>Confirms a suggested transfer (D-011), linking the two sides as the transfers feature does.</summary>
    /// <returns>The error that prevented it, or null when the transfer was created.</returns>
    public async Task<DomainError?> ConfirmTransferAsync(TransferPairRequest request, CancellationToken cancellationToken)
    {
        if (await FindPairAsync(request, cancellationToken) is not { } pair)
        {
            return TransactionErrors.NotFound;
        }

        if (!await IsSuggestionAsync(pair.Outgoing, pair.Incoming, cancellationToken))
        {
            return ReviewErrors.InvalidPair;
        }

        // Money that enters a card pays its oldest closed bill still open (D-115); other accounts have no bills
        var paidBillId = await OldestOpenBillAsync(pair.Incoming.Transaction, cancellationToken);
        var transfer = Transfer.Create(pair.Outgoing.Transaction, pair.Incoming.Transaction, paidBillId);
        if (!transfer.IsSuccess)
        {
            return ReviewErrors.InvalidPair;
        }

        // Money that enters the card by transfer pays a bill, and is not part of the purchases of one
        pair.Incoming.Transaction.AssignToBill(null);
        db.Add(transfer.Value);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    /// <summary>
    /// The bill closed by the day of the payment whose purchases are not covered yet by the payments that point to it,
    /// the same sums the card screen shows.
    /// </summary>
    private Task<Guid?> OldestOpenBillAsync(Transaction incoming, CancellationToken cancellationToken) =>
        db.Bills
            .Where(bill => bill.AccountId == incoming.AccountId && bill.ClosingDate <= incoming.Date)
            .Where(bill =>
                -db.Transactions.Where(item => item.BillId == bill.Id).Sum(item => item.Amount)
                > (from transfer in db.Transfers
                   where transfer.PaidBillId == bill.Id
                   join paid in db.Transactions on transfer.IncomingTransactionId equals paid.Id
                   select paid.Amount).Sum())
            .OrderBy(bill => bill.ClosingDate)
            .Select(bill => (Guid?)bill.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>Stops suggesting a pair the user said is not a transfer. Dismissing it again changes nothing.</summary>
    /// <returns>The error that prevented it, or null when the pair is dismissed.</returns>
    public async Task<DomainError?> DismissTransferAsync(TransferPairRequest request, CancellationToken cancellationToken)
    {
        // Both must belong to the user, so nobody stores a pair with the transactions of someone else
        Guid[] ids = [request.OutgoingId, request.IncomingId];
        if (await db.Transactions.CountAsync(transaction => ids.Contains(transaction.Id), cancellationToken) != ids.Distinct().Count())
        {
            return TransactionErrors.NotFound;
        }

        var isDismissed = await db.DismissedTransfers.AnyAsync(
            pair => pair.OutgoingId == request.OutgoingId && pair.IncomingId == request.IncomingId, cancellationToken);

        if (!isDismissed)
        {
            db.Add(DismissedTransfer.Create(currentUser.Id, request.OutgoingId, request.IncomingId));
            await db.SaveChangesAsync(cancellationToken);
        }

        return null;
    }

    /// <summary>Stops asking about a manual transaction of a synced account that has no pair at Pluggy (D-068).</summary>
    /// <returns>The error that prevented it, or null when the transaction is kept.</returns>
    public async Task<DomainError?> KeepWithoutMatchAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await db.Transactions.SingleOrDefaultAsync(transaction => transaction.Id == id, cancellationToken) is not { } transaction)
        {
            return TransactionErrors.NotFound;
        }

        var isSynced = await LinkedAccounts().AnyAsync(linked => linked.AccountId == transaction.AccountId, cancellationToken);
        if (!isSynced)
        {
            return ReviewErrors.NotManual;
        }

        if (transaction.KeepWithoutMatch(timeProvider.GetUtcNow()) is { } error)
        {
            return error;
        }

        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    private static ReviewTransaction ToReview(Transaction transaction, Account account) => new(
        transaction.Id,
        transaction.AccountId,
        account.Name,
        transaction.Amount,
        account.CurrencyCode,
        transaction.Date,
        transaction.Description,
        transaction.ExternalId is not null);

    private static IEnumerable<Transaction> Newest(IEnumerable<Transaction> transactions) =>
        transactions.OrderByDescending(transaction => transaction.Date).ThenByDescending(transaction => transaction.Id);

    private static DateOnly Max(DateOnly first, DateOnly second) => first > second ? first : second;

    /// <summary>The transactions that are not a side of a transfer.</summary>
    private IQueryable<Transaction> OutsideTransfers() => db.Transactions.Where(transaction => !db.Transfers.Any(
        transfer => transfer.OutgoingTransactionId == transaction.Id || transfer.IncomingTransactionId == transaction.Id));

    /// <summary>The accounts of the app that receive the transactions of a Pluggy account, and since when.</summary>
    private IQueryable<LinkedAccount> LinkedAccounts() =>
        from external in db.ExternalAccounts
        where external.Choice == ExternalAccountChoice.Linked && external.AccountId != null
        join connection in db.BankConnections on external.ConnectionId equals connection.Id
        select new LinkedAccount { AccountId = external.AccountId!.Value, HistoryFrom = connection.HistoryFrom };

    /// <summary>
    /// The suggested transfers. The database only narrows the search to transactions with a partner of the
    /// opposite amount close in date; the rule itself is the one of the Domain (D-066).
    /// </summary>
    private async Task<IReadOnlyList<TransferPair>> FindTransfersAsync(
        Dictionary<Guid, Account> accounts, CancellationToken cancellationToken)
    {
        const int days = TransferMatching.MaxDaysApart;
        var open = OutsideTransfers();
        var candidates = await open
            .Where(transaction => transaction.InstallmentPurchaseId == null)
            .Where(transaction => open.Any(other =>
                other.Amount == -transaction.Amount
                && other.AccountId != transaction.AccountId
                && other.Date >= transaction.Date.AddDays(-days)
                && other.Date <= transaction.Date.AddDays(days)
                && (transaction.ExternalId != null || other.ExternalId != null)))
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var dismissed = (await db.DismissedTransfers
                .Select(pair => new { pair.OutgoingId, pair.IncomingId })
                .ToListAsync(cancellationToken))
            .Select(pair => (pair.OutgoingId, pair.IncomingId))
            .ToHashSet();

        return TransferMatching.FindPairs(
            [.. candidates.Select(transaction => new TransferCandidate(transaction, accounts[transaction.AccountId].CurrencyCode))],
            dismissed);
    }

    /// <summary>
    /// Manual and imported transactions that could be merged (D-068). Nothing is merged here, not even a one to one
    /// pair, which happens when the manual one was typed after the import: the user confirms it.
    /// </summary>
    private async Task<IReadOnlyList<MatchGroup>> FindGroupsAsync(CancellationToken cancellationToken)
    {
        const int days = ManualMatching.MaxDaysApart;
        var manual = OpenManual();
        var imported = db.Transactions.Where(transaction =>
            transaction.ExternalId != null && transaction.InstallmentPurchaseId == null && transaction.MergedAt == null);

        // The database narrows both sides to the transactions with a candidate; the rule itself is the Domain's
        var manualCandidates = await manual
            .Where(transaction => imported.Any(other =>
                other.AccountId == transaction.AccountId
                && other.Amount == transaction.Amount
                && other.Date >= transaction.Date.AddDays(-days)
                && other.Date <= transaction.Date.AddDays(days)))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var importedCandidates = await imported
            .Where(transaction => manual.Any(other =>
                other.AccountId == transaction.AccountId
                && other.Amount == transaction.Amount
                && other.Date >= transaction.Date.AddDays(-days)
                && other.Date <= transaction.Date.AddDays(days)))
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return ManualMatching.FindGroups(manualCandidates, importedCandidates);
    }

    /// <summary>
    /// Manual transactions of synced accounts, 5 days old or more, from the first day the connection imports. The
    /// caller leaves out the ones with a candidate, which show as a possible merge.
    /// </summary>
    private async Task<List<Transaction>> FindUnmatchedAsync(CancellationToken cancellationToken)
    {
        var limit = timeProvider.Today().AddDays(-UnmatchedAfterDays);
        var linked = LinkedAccounts();

        return await OpenManual()
            .Where(transaction => transaction.Date <= limit)
            .Where(transaction => linked.Any(account => account.AccountId == transaction.AccountId && account.HistoryFrom <= transaction.Date))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    /// <summary>Imported transactions without a category, outside a transfer.</summary>
    private Task<List<Transaction>> FindUncategorizedAsync(CancellationToken cancellationToken) =>
        OutsideTransfers()
            .Where(transaction => transaction.ExternalId != null && transaction.CategoryId == null)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    private IQueryable<Transaction> OpenManual() => db.Transactions.Where(transaction =>
        transaction.ExternalId == null && transaction.InstallmentPurchaseId == null && transaction.KeptWithoutMatchAt == null);

    /// <summary>Loads both sides of a pair with the currency of their accounts, or null when one is not found.</summary>
    private async Task<(TransferCandidate Outgoing, TransferCandidate Incoming)?> FindPairAsync(
        TransferPairRequest request, CancellationToken cancellationToken)
    {
        Guid[] ids = [request.OutgoingId, request.IncomingId];
        var found = await (
                from transaction in db.Transactions
                where ids.Contains(transaction.Id)
                join account in db.Accounts on transaction.AccountId equals account.Id
                select new { Transaction = transaction, account.CurrencyCode })
            .ToDictionaryAsync(item => item.Transaction.Id, cancellationToken);

        return found.TryGetValue(request.OutgoingId, out var outgoing) && found.TryGetValue(request.IncomingId, out var incoming)
            ? (new TransferCandidate(outgoing.Transaction, outgoing.CurrencyCode), new TransferCandidate(incoming.Transaction, incoming.CurrencyCode))
            : null;
    }

    /// <summary>The same rule as the suggestions: a valid pair, outside any transfer, and not dismissed.</summary>
    private async Task<bool> IsSuggestionAsync(TransferCandidate outgoing, TransferCandidate incoming, CancellationToken cancellationToken)
    {
        if (!TransferMatching.IsPair(outgoing, incoming))
        {
            return false;
        }

        Guid[] ids = [outgoing.Transaction.Id, incoming.Transaction.Id];
        var isLinked = await db.Transfers.AnyAsync(
            transfer => ids.Contains(transfer.OutgoingTransactionId) || ids.Contains(transfer.IncomingTransactionId),
            cancellationToken);
        var isDismissed = await db.DismissedTransfers.AnyAsync(
            pair => pair.OutgoingId == outgoing.Transaction.Id && pair.IncomingId == incoming.Transaction.Id,
            cancellationToken);

        return !isLinked && !isDismissed;
    }

    // Properties, not a constructor, so EF Core can translate a filter on them inside other queries
    private sealed class LinkedAccount
    {
        public Guid AccountId { get; init; }

        public DateOnly HistoryFrom { get; init; }
    }
}
