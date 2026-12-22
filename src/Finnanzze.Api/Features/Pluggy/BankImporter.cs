using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Data.Configurations;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Api.Features.Review;
using Finnanzze.Api.Features.Rules;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Reads a connection from Pluggy and brings its news into the app: the accounts, for the user to choose, and the
/// transactions of the linked accounts. It runs as the owner of the connection, in a request or in the job.
/// </summary>
public sealed partial class BankImporter(
    FinnanzzeDbContext db, PluggyClient pluggy, ConnectionSyncLock syncLock, BillAssigner bills, TransactionMerger merger, TransactionCategorizer categorizer, TimeProvider timeProvider,
    ILogger<BankImporter> logger)
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>Syncs one connection, keeps the run in its history and saves. A failure at Pluggy is kept, not thrown.</summary>
    public async Task SyncAsync(BankConnection connection, SyncTrigger trigger, CancellationToken cancellationToken)
    {
        // One sync of a connection at a time, so two of them never import the same transactions
        using var held = await syncLock.AcquireAsync(connection.Id, cancellationToken);
        var run = SyncRun.Start(connection, trigger, timeProvider.GetUtcNow());
        db.Add(run);
        string? errorCode = null;
        try
        {
            var item = await pluggy.GetItemAsync(connection.ItemId, cancellationToken);
            var accounts = await RefreshAccountsAsync(connection, cancellationToken);

            foreach (var account in accounts.Where(account => account.Choice == ExternalAccountChoice.Linked))
            {
                var counts = await ImportAsync(connection, account, cancellationToken);
                run.Count(counts.Imported, counts.Merged);
            }

            connection.RecordSuccess(item.Status, item.LastUpdatedAt, timeProvider.GetUtcNow());
        }
        catch (Exception exception) when (FailureCode(exception, cancellationToken) is { } code)
        {
            errorCode = code;
            LogFailed(logger, (exception as PluggyException)?.Status ?? 0, code);
        }

        if (errorCode is not null)
        {
            connection.RecordFailure(errorCode);
        }

        run.Finish(timeProvider.GetUtcNow(), errorCode);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// The code kept for a failure of Pluggy or of the way to it, which the sync records instead of throwing; null for
    /// any other exception, which is a bug and goes up.
    /// </summary>
    public static string? FailureCode(Exception exception, CancellationToken cancellationToken) => exception switch
    {
        PluggyException pluggyException => ErrorCode(pluggyException),
        HttpRequestException => "UNREACHABLE",

        // A slow answer, and not the app shutting down, which cancels the token given
        OperationCanceledException when !cancellationToken.IsCancellationRequested => "TIMEOUT",
        _ => null,
    };

    /// <summary>The code kept on the connection and in the history, short enough for both columns.</summary>
    public static string ErrorCode(PluggyException exception)
    {
        var code = exception.Code ?? $"HTTP_{exception.Status}";
        return code.Length > SyncRun.ErrorCodeMaxLength ? code[..SyncRun.ErrorCodeMaxLength] : code;
    }

    /// <summary>Brings the transactions of one linked account. The caller saves.</summary>
    /// <returns>How many transactions are new, and how many manual ones took the data of an imported one.</returns>
    public async Task<ImportCounts> ImportAsync(BankConnection connection, ExternalAccount external, CancellationToken cancellationToken)
    {
        var accountId = external.AccountId ?? throw new InvalidOperationException("Only a linked account is imported.");
        var transactions = await pluggy.GetTransactionsAsync(
            external.ExternalId, external.ImportFrom(connection.HistoryFrom), cancellationToken);

        // A transaction the user deleted keeps its row, so it is known here and does not come back
        var known = await db.Transactions
            .IgnoreQueryFilters([EntityConfiguration<Transaction>.SoftDeleteFilter])
            .Where(transaction => transaction.AccountId == accountId && transaction.ExternalId != null)
            .ToDictionaryAsync(transaction => transaction.ExternalId!, cancellationToken);

        // A side of a transfer keeps its amount and date, or the two sides would differ (D-104)
        var ofAccount = db.Transactions.Where(transaction => transaction.AccountId == accountId).Select(transaction => transaction.Id);
        var inTransfer = (await db.Transfers
                .Where(transfer => ofAccount.Contains(transfer.OutgoingTransactionId) || ofAccount.Contains(transfer.IncomingTransactionId))
                .Select(transfer => new[] { transfer.OutgoingTransactionId, transfer.IncomingTransactionId })
                .ToListAsync(cancellationToken))
            .SelectMany(ids => ids)
            .ToHashSet();

        var idsInThisImport = transactions.Select(transaction => transaction.Id).ToHashSet();
        var added = new List<Transaction>();
        var moved = new List<Transaction>();
        var skipped = 0;
        foreach (var data in transactions.Select(ToData))
        {
            // After a renewal the same transaction comes with a new id; the old row takes it instead of a copy (D-061)
            if (!known.ContainsKey(data.ExternalId)
                && Reconciliation.PreviousTransaction(known.Values, idsInThisImport, data.Amount, data.Date, data.Description)
                    is { ExternalId: { } oldId } previous)
            {
                known.Remove(oldId);
                previous.ReplaceExternalId(data.ExternalId);
                known[data.ExternalId] = previous;
            }

            if (known.TryGetValue(data.ExternalId, out var existing))
            {
                var date = existing.Date;
                if (existing.DeletedAt is null && !inTransfer.Contains(existing.Id) && existing.RefreshImported(data)
                    && existing.Date != date)
                {
                    moved.Add(existing);
                }

                continue;
            }

            // A zero amount, which the app does not accept, is left out (and counted)
            var created = Transaction.CreateImported(connection.UserId, accountId, data);
            if (created.IsSuccess)
            {
                added.Add(created.Value);
                known[data.ExternalId] = created.Value;
            }
            else
            {
                skipped++;
            }
        }

        if (skipped > 0)
        {
            // Only how many, never which ones (D-090)
            LogSkipped(logger, skipped);
        }

        // The rules first, then the Pluggy category (D-113); a merge below can still give the manual one's category
        if (added.Count > 0)
        {
            var chooser = await categorizer.LoadAsync(cancellationToken);
            added.ForEach(transaction => transaction.Categorize(chooser.For(transaction)));
        }

        db.AddRange(added);
        await bills.AssignByDateAsync(accountId, [.. added, .. moved], cancellationToken);
        var merged = await MergeManualAsync(accountId, added, cancellationToken);
        external.MarkImported(timeProvider.Today());
        return new ImportCounts(added.Count, merged);
    }

    /// <summary>
    /// Merges the new transactions with the manual ones they stand for, only when each pair is one to one (D-068).
    /// The others stay apart and show in the review.
    /// </summary>
    /// <returns>How many manual transactions were merged.</returns>
    private async Task<int> MergeManualAsync(Guid accountId, List<Transaction> added, CancellationToken cancellationToken)
    {
        if (added.Count == 0)
        {
            return 0;
        }

        var from = added.Min(transaction => transaction.Date).AddDays(-ManualMatching.MaxDaysApart);
        var to = added.Max(transaction => transaction.Date).AddDays(ManualMatching.MaxDaysApart);
        var manual = await db.Transactions
            .Where(transaction => transaction.AccountId == accountId && transaction.ExternalId == null)
            .Where(transaction => transaction.InstallmentPurchaseId == null && transaction.KeptWithoutMatchAt == null)
            .Where(transaction => transaction.Date >= from && transaction.Date <= to)
            .ToListAsync(cancellationToken);

        // A manual transaction that also matches an older imported one, still unmerged, is not clear: the review asks
        var older = await db.Transactions
            .Where(transaction => transaction.AccountId == accountId && transaction.ExternalId != null)
            .Where(transaction => transaction.MergedAt == null && transaction.InstallmentPurchaseId == null)
            .Where(transaction => transaction.Date >= from.AddDays(-ManualMatching.MaxDaysApart)
                && transaction.Date <= to.AddDays(ManualMatching.MaxDaysApart))
            .ToListAsync(cancellationToken);
        manual.RemoveAll(item => older.Exists(imported => ManualMatching.AreCandidates(item, imported)));

        var merged = 0;
        foreach (var pair in ManualMatching.FindAutomatic(manual, added))
        {
            if (await merger.MergeAsync(pair.Manual, pair.Imported, cancellationToken) is null)
            {
                merged++;
            }
        }

        return merged;
    }

    /// <returns>
    /// The accounts Pluggy lists now, old ones matched by their new ids. One it stopped listing, and that no new one
    /// matched, is left out: asking for its transactions would fail the whole sync, and its link stays until the user
    /// changes it.
    /// </returns>
    private async Task<List<ExternalAccount>> RefreshAccountsAsync(BankConnection connection, CancellationToken cancellationToken)
    {
        var fromPluggy = await pluggy.GetAccountsAsync(connection.ItemId, cancellationToken);
        var saved = await db.ExternalAccounts
            .Where(account => account.ConnectionId == connection.Id)
            .ToListAsync(cancellationToken);

        // The accounts Pluggy no longer lists; after a renewal they come back with new ids (D-061)
        var missing = saved.Where(existing => fromPluggy.All(account => account.Id != existing.ExternalId)).ToList();

        foreach (var account in fromPluggy)
        {
            var existing = saved.Find(item => item.ExternalId == account.Id);
            if (existing is null && Reconciliation.PreviousAccount(
                    missing, ExternalAccount.TypeFor(account.Type, account.Subtype), account.CurrencyCode.ToUpperInvariant(),
                    ExternalAccount.EndOf(account.Number)) is { } previous)
            {
                previous.Reattach(account.Id);
                missing.Remove(previous);
                existing = previous;
            }

            if (existing is not null)
            {
                existing.Refresh(account.Name, account.Number, account.CurrencyCode, account.Balance);
                continue;
            }

            var created = ExternalAccount.Create(
                connection.UserId, connection.Id, account.Id, account.Name, ExternalAccount.TypeFor(account.Type, account.Subtype),
                account.Number, account.CurrencyCode, account.Balance);
            db.Add(created);
            saved.Add(created);
        }

        return saved.FindAll(account => missing.All(gone => gone.Id != account.Id));
    }

    /// <summary>Turns a Pluggy transaction into what the app keeps, with the rules seen in the real data (D-111).</summary>
    private static ImportedData ToData(PluggyTransaction transaction)
    {
        var isDebit = transaction.Type == "DEBIT";
        var (counterpart, samePerson) = ImportRules.Parties(
            isDebit,
            transaction.PaymentData?.Payer?.DocumentNumber?.Value,
            transaction.PaymentData?.Receiver?.DocumentNumber?.Value);

        return new ImportedData(
            transaction.Id,
            ImportRules.SignedAmount(transaction.Amount, isDebit),
            ImportRules.LocalDate(transaction.Date, SaoPaulo),
            ImportRules.Description(transaction.Description),
            transaction.Status == "PENDING",
            counterpart,
            samePerson,
            transaction.CategoryId);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Count} Pluggy transactions with a zero amount were left out")]
    private static partial void LogSkipped(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A Pluggy sync failed with status {Status} and code {Code}")]
    private static partial void LogFailed(ILogger logger, int status, string? code);
}

/// <param name="Imported">New transactions saved.</param>
/// <param name="Merged">Manual transactions that took the data of an imported one (D-068).</param>
public sealed record ImportCounts(int Imported, int Merged);
