using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Data.Configurations;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Reads a connection from Pluggy and brings its news into the app: the accounts, for the user to choose, and the
/// transactions of the linked accounts. It runs as the owner of the connection, in a request or in the job.
/// </summary>
public sealed partial class BankImporter(
    FinnanzzeDbContext db, PluggyClient pluggy, BillAssigner bills, TimeProvider timeProvider, ILogger<BankImporter> logger)
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>Syncs one connection and saves. A failure at Pluggy is kept on the connection, not thrown.</summary>
    public async Task SyncAsync(BankConnection connection, CancellationToken cancellationToken)
    {
        try
        {
            var item = await pluggy.GetItemAsync(connection.ItemId, cancellationToken);
            var accounts = await RefreshAccountsAsync(connection, cancellationToken);

            foreach (var account in accounts.Where(account => account.Choice == ExternalAccountChoice.Linked))
            {
                await ImportAsync(connection, account, cancellationToken);
            }

            connection.RecordSuccess(item.Status, item.LastUpdatedAt, timeProvider.GetUtcNow());
        }
        catch (PluggyException exception)
        {
            connection.RecordFailure(exception.Code ?? $"HTTP_{exception.Status}");
            LogFailed(logger, exception.Status, exception.Code);
        }
        catch (HttpRequestException)
        {
            connection.RecordFailure("UNREACHABLE");
            LogFailed(logger, 0, "UNREACHABLE");
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Brings the transactions of one linked account. The caller saves.</summary>
    /// <returns>How many transactions are new.</returns>
    public async Task<int> ImportAsync(BankConnection connection, ExternalAccount external, CancellationToken cancellationToken)
    {
        var accountId = external.AccountId ?? throw new InvalidOperationException("Only a linked account is imported.");
        var transactions = await pluggy.GetTransactionsAsync(
            external.ExternalId, external.ImportFrom(connection.HistoryFrom), cancellationToken);

        // A transaction the user deleted keeps its row, so it is known here and does not come back
        var known = await db.Transactions
            .IgnoreQueryFilters([EntityConfiguration<Transaction>.SoftDeleteFilter])
            .Where(transaction => transaction.AccountId == accountId && transaction.ExternalId != null)
            .ToDictionaryAsync(transaction => transaction.ExternalId!, cancellationToken);

        var added = new List<Transaction>();
        foreach (var data in transactions.Select(ToData))
        {
            if (known.TryGetValue(data.ExternalId, out var existing))
            {
                if (existing.DeletedAt is null)
                {
                    existing.RefreshImported(data);
                }

                continue;
            }

            // A zero amount, which the app does not accept, is left out
            var created = Transaction.CreateImported(connection.UserId, accountId, data);
            if (created.IsSuccess)
            {
                added.Add(created.Value);
                known[data.ExternalId] = created.Value;
            }
        }

        db.AddRange(added);
        await bills.AssignByDateAsync(accountId, added, cancellationToken);
        external.MarkImported(timeProvider.Today());
        return added.Count;
    }

    private async Task<List<ExternalAccount>> RefreshAccountsAsync(BankConnection connection, CancellationToken cancellationToken)
    {
        var fromPluggy = await pluggy.GetAccountsAsync(connection.ItemId, cancellationToken);
        var saved = await db.ExternalAccounts
            .Where(account => account.ConnectionId == connection.Id)
            .ToListAsync(cancellationToken);

        foreach (var account in fromPluggy)
        {
            if (saved.Find(existing => existing.ExternalId == account.Id) is { } existing)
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

        return saved;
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "A Pluggy sync failed with status {Status} and code {Code}")]
    private static partial void LogFailed(ILogger logger, int status, string? code);
}
