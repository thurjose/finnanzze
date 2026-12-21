using System.Linq.Expressions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>The connections screen: add, rename, remove, sync now, and choose what each Pluggy account becomes.</summary>
public sealed class BankConnectionService(
    FinnanzzeDbContext db, ICurrentUser currentUser, BankImporter importer, TimeProvider timeProvider,
    IOptions<PluggyOptions> options)
{
    public async Task<BankConnectionsResponse> ListAsync(CancellationToken cancellationToken)
    {
        var accounts = await db.ExternalAccounts
            .OrderBy(account => account.Name)
            .Select(ToResponse())
            .ToListAsync(cancellationToken);
        var connections = await db.BankConnections.OrderBy(connection => connection.Name).ToListAsync(cancellationToken);

        return new BankConnectionsResponse(
            options.Value.IsConfigured,
            [.. connections.Select(connection => ToResponse(connection, accounts.Where(account => account.ConnectionId == connection.Id)))]);
    }

    /// <summary>Adds the connection and syncs it at once, so its accounts are ready to choose.</summary>
    public async Task<Result<BankConnectionResponse>> CreateAsync(CreateBankConnectionRequest request, CancellationToken cancellationToken)
    {
        if (!options.Value.IsConfigured)
        {
            return Result.Failure<BankConnectionResponse>(SyncErrors.NotConfigured);
        }

        var itemId = request.ItemId.Trim();
        if (await db.BankConnections.AnyAsync(connection => connection.ItemId == itemId, cancellationToken))
        {
            return Result.Failure<BankConnectionResponse>(SyncErrors.DuplicateItem);
        }

        var historyFrom = ImportRules.HistoryStart(timeProvider.Today(), request.HistoryMonths);
        var connection = BankConnection.Create(currentUser.Id, request.Name, itemId, request.ConsentExpiresOn, historyFrom);
        if (!connection.IsSuccess)
        {
            return Result.Failure<BankConnectionResponse>(connection.Error);
        }

        db.Add(connection.Value);
        await importer.SyncAsync(connection.Value, cancellationToken);
        return await GetAsync(connection.Value.Id, cancellationToken);
    }

    public async Task<Result<BankConnectionResponse>> UpdateAsync(
        Guid id, UpdateBankConnectionRequest request, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } connection)
        {
            return Result.Failure<BankConnectionResponse>(SyncErrors.ConnectionNotFound);
        }

        if (connection.Update(request.Name, request.ConsentExpiresOn) is { } error)
        {
            return Result.Failure<BankConnectionResponse>(error);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<Result<BankConnectionResponse>> SyncAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } connection)
        {
            return Result.Failure<BankConnectionResponse>(SyncErrors.ConnectionNotFound);
        }

        await importer.SyncAsync(connection, cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Removes the connection and its Pluggy accounts. The imported transactions stay: they are the user's
    /// history, and the accounts of the app are not touched.
    /// </summary>
    public async Task<DomainError?> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } connection)
        {
            return SyncErrors.ConnectionNotFound;
        }

        db.RemoveRange(await db.ExternalAccounts.Where(account => account.ConnectionId == id).ToListAsync(cancellationToken));
        db.Remove(connection);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    /// <summary>Creates, links or ignores a Pluggy account. A linked account imports its history right away.</summary>
    public async Task<Result<BankConnectionResponse>> ChooseAsync(
        Guid connectionId, Guid externalAccountId, ChooseExternalAccountRequest request, CancellationToken cancellationToken)
    {
        var connection = await FindAsync(connectionId, cancellationToken);
        var external = await db.ExternalAccounts.SingleOrDefaultAsync(
            account => account.Id == externalAccountId && account.ConnectionId == connectionId, cancellationToken);
        if (connection is null || external is null)
        {
            return Result.Failure<BankConnectionResponse>(SyncErrors.ExternalAccountNotFound);
        }

        var error = request.Action switch
        {
            ExternalAccountAction.Ignore => Ignore(external),
            ExternalAccountAction.Create => await CreateAccountAsync(connection, external, cancellationToken),
            _ => await LinkAsync(connection, external, request.AccountId!.Value, cancellationToken),
        };
        if (error is not null)
        {
            return Result.Failure<BankConnectionResponse>(error);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(connectionId, cancellationToken);
    }

    private static DomainError? Ignore(ExternalAccount external)
    {
        external.Ignore();
        return null;
    }

    private async Task<DomainError?> LinkAsync(
        BankConnection connection, ExternalAccount external, Guid accountId, CancellationToken cancellationToken)
    {
        if (await db.Accounts.SingleOrDefaultAsync(account => account.Id == accountId, cancellationToken) is not { } account)
        {
            return AccountErrors.NotFound;
        }

        // One Pluggy account per account of the app, or the same transactions would arrive twice
        if (await db.ExternalAccounts.AnyAsync(
                other => other.AccountId == accountId && other.Id != external.Id, cancellationToken))
        {
            return SyncErrors.AccountAlreadyLinked;
        }

        if (external.LinkTo(account) is { } error)
        {
            return error;
        }

        return await ImportAsync(connection, external, cancellationToken);
    }

    /// <summary>
    /// Creates an account with the name, type and currency of the Pluggy account. For a bank account, the opening
    /// balance is set after the import, so the balance in the app matches the bank's on the first day.
    /// </summary>
    private async Task<DomainError?> CreateAccountAsync(
        BankConnection connection, ExternalAccount external, CancellationToken cancellationToken)
    {
        var account = Account.Create(currentUser.Id, external.Name, external.SuggestedType, external.CurrencyCode, 0m);
        if (!account.IsSuccess)
        {
            return account.Error;
        }

        db.Add(account.Value);
        external.LinkTo(account.Value);
        if (await ImportAsync(connection, external, cancellationToken) is { } error)
        {
            return error;
        }

        if (account.Value.Type != AccountType.CreditCard)
        {
            var imported = db.ChangeTracker.Entries<Domain.Transactions.Transaction>()
                .Where(entry => entry.Entity.AccountId == account.Value.Id)
                .Sum(entry => entry.Entity.Amount);
            account.Value.Update(account.Value.Name, external.Balance - imported);
        }

        return null;
    }

    private async Task<DomainError?> ImportAsync(BankConnection connection, ExternalAccount external, CancellationToken cancellationToken)
    {
        try
        {
            await importer.ImportAsync(connection, external, cancellationToken);
            return null;
        }
        catch (PluggyException exception)
        {
            connection.RecordFailure(exception.Code ?? $"HTTP_{exception.Status}");
            return SyncErrors.ImportFailed;
        }
    }

    private Task<BankConnection?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.BankConnections.SingleOrDefaultAsync(connection => connection.Id == id, cancellationToken);

    private async Task<Result<BankConnectionResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var list = await ListAsync(cancellationToken);
        return list.Connections.SingleOrDefault(connection => connection.Id == id) is { } connection
            ? Result.Success(connection)
            : Result.Failure<BankConnectionResponse>(SyncErrors.ConnectionNotFound);
    }

    private static BankConnectionResponse ToResponse(BankConnection connection, IEnumerable<ExternalAccountRow> accounts) => new(
        connection.Id,
        connection.Name,
        connection.ItemId,
        connection.ConsentExpiresOn,
        connection.HistoryFrom,
        connection.Status,
        connection.PluggyUpdatedAt,
        connection.LastSyncedAt,
        connection.LastError,
        [.. accounts.Select(account => account.Response)]);

    private static Expression<Func<ExternalAccount, ExternalAccountRow>> ToResponse() => account => new ExternalAccountRow(
        account.ConnectionId,
        new ExternalAccountResponse(
            account.Id,
            account.Name,
            account.SuggestedType,
            account.NumberEnd,
            account.CurrencyCode,
            account.Balance,
            account.Choice,
            account.AccountId));

    private sealed record ExternalAccountRow(Guid ConnectionId, ExternalAccountResponse Response);
}
