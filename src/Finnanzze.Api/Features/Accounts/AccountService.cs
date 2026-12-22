using System.Linq.Expressions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Accounts;

public sealed class AccountService(FinnanzzeDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<AccountResponse>> ListAsync(CancellationToken cancellationToken) =>
        await db.Accounts.OrderBy(account => account.Name).Select(ToResponse()).ToListAsync(cancellationToken);

    public async Task<Result<AccountResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.Where(account => account.Id == id)
            .Select(ToResponse())
            .SingleOrDefaultAsync(cancellationToken);

        return account is null ? Result.Failure<AccountResponse>(AccountErrors.NotFound) : Result.Success(account);
    }

    public async Task<Result<AccountResponse>> CreateAsync(
        CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var account = Account.Create(
            currentUser.Id, request.Name, request.Type, request.CurrencyCode, request.OpeningBalance);

        if (!account.IsSuccess)
        {
            return Result.Failure<AccountResponse>(account.Error);
        }

        db.Add(account.Value);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(account.Value.Id, cancellationToken);
    }

    public async Task<Result<AccountResponse>> UpdateAsync(
        Guid id, UpdateAccountRequest request, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

        if (account is null)
        {
            return Result.Failure<AccountResponse>(AccountErrors.NotFound);
        }

        if (account.Update(request.Name, request.OpeningBalance) is { } error)
        {
            return Result.Failure<AccountResponse>(error);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <returns>The error that prevented the deletion, or null when the account was deleted.</returns>
    public async Task<DomainError?> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

        if (account is null)
        {
            return AccountErrors.NotFound;
        }

        if (await db.Transactions.AnyAsync(transaction => transaction.AccountId == id, cancellationToken))
        {
            return AccountErrors.HasTransactions;
        }

        // A Pluggy account that fed it would import into an account nobody sees, so it waits for a new choice
        var linked = await db.ExternalAccounts.Where(external => external.AccountId == id).ToListAsync(cancellationToken);
        linked.ForEach(external => external.Unlink());
        db.Remove(account);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    // The database adds up the balance, so listing accounts never loads their transactions.
    // Future installments are left out: they count in the used limit of the card (D-107).
    private Expression<Func<Account, AccountResponse>> ToResponse()
    {
        var today = timeProvider.Today();

        return account => new AccountResponse(
            account.Id,
            account.Name,
            account.Type,
            account.CurrencyCode,
            account.OpeningBalance,
            account.OpeningBalance + db.Transactions
                .Where(transaction => transaction.AccountId == account.Id && transaction.Date <= today)
                .Sum(transaction => transaction.Amount));
    }
}
