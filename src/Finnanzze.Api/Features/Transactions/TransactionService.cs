using System.Linq.Expressions;
using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Transactions;

public sealed class TransactionService(FinnanzzeDbContext db, ICurrentUser currentUser)
{
    public async Task<TransactionPage> ListAsync(ListTransactionsRequest request, CancellationToken cancellationToken)
    {
        var query = db.Transactions
            .Where(transaction => request.From == null || transaction.Date >= request.From)
            .Where(transaction => request.To == null || transaction.Date <= request.To)
            .Where(transaction => request.AccountId == null || transaction.AccountId == request.AccountId)
            .Where(transaction => request.CategoryId == null || transaction.CategoryId == request.CategoryId);

        var totalItems = await query.CountAsync(cancellationToken);

        // The id breaks the tie between transactions of the same day, so pages never repeat or skip one
        var items = await query
            .OrderByDescending(transaction => transaction.Date).ThenByDescending(transaction => transaction.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(ToResponse())
            .ToListAsync(cancellationToken);

        return new TransactionPage(items, request.Page, request.PageSize, totalItems);
    }

    public async Task<Result<TransactionResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await db.Transactions.Where(transaction => transaction.Id == id)
            .Select(ToResponse())
            .SingleOrDefaultAsync(cancellationToken);

        return transaction is null
            ? Result.Failure<TransactionResponse>(TransactionErrors.NotFound)
            : Result.Success(transaction);
    }

    public async Task<Result<TransactionResponse>> CreateAsync(
        CreateTransactionRequest request, CancellationToken cancellationToken)
    {
        // These searches only see the user's own data, so nobody can use the account of someone else
        if (!await db.Accounts.AnyAsync(account => account.Id == request.AccountId, cancellationToken))
        {
            return Result.Failure<TransactionResponse>(TransactionErrors.UnknownAccount);
        }

        if (!await CategoryExistsAsync(request.CategoryId, cancellationToken))
        {
            return Result.Failure<TransactionResponse>(TransactionErrors.UnknownCategory);
        }

        var transaction = Transaction.Create(
            currentUser.Id, request.AccountId, request.Amount, request.Date, request.Description);

        if (!transaction.IsSuccess)
        {
            return Result.Failure<TransactionResponse>(transaction.Error);
        }

        transaction.Value.Categorize(request.CategoryId);
        db.Add(transaction.Value);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(transaction.Value.Id, cancellationToken);
    }

    public async Task<Result<TransactionResponse>> UpdateAsync(
        Guid id, UpdateTransactionRequest request, CancellationToken cancellationToken)
    {
        if (await db.Transactions.SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is not { } transaction)
        {
            return Result.Failure<TransactionResponse>(TransactionErrors.NotFound);
        }

        if (!await CategoryExistsAsync(request.CategoryId, cancellationToken))
        {
            return Result.Failure<TransactionResponse>(TransactionErrors.UnknownCategory);
        }

        // Changing one side alone would leave the two sides of the transfer with different amounts
        if (request.Amount != transaction.Amount && await FindTransferAsync(id, cancellationToken) is not null)
        {
            return Result.Failure<TransactionResponse>(TransactionErrors.InTransfer);
        }

        if (transaction.Update(request.Amount, request.Date, request.Description) is { } error)
        {
            return Result.Failure<TransactionResponse>(error);
        }

        transaction.Categorize(request.CategoryId);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>Deletes the transaction and undoes its transfer: the other side becomes a common transaction.</summary>
    /// <returns>The error that prevented the deletion, or null when the transaction was deleted.</returns>
    public async Task<DomainError?> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await db.Transactions.SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is not { } transaction)
        {
            return TransactionErrors.NotFound;
        }

        if (await FindTransferAsync(id, cancellationToken) is { } transfer)
        {
            db.Remove(transfer);
        }

        db.Remove(transaction);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    private async Task<bool> CategoryExistsAsync(Guid? id, CancellationToken cancellationToken) =>
        id is null || await db.Categories.AnyAsync(category => category.Id == id, cancellationToken);

    private Task<Transfer?> FindTransferAsync(Guid transactionId, CancellationToken cancellationToken) =>
        db.Transfers.SingleOrDefaultAsync(
            transfer => transfer.OutgoingTransactionId == transactionId
                || transfer.IncomingTransactionId == transactionId,
            cancellationToken);

    private Expression<Func<Transaction, TransactionResponse>> ToResponse() => transaction => new TransactionResponse(
        transaction.Id,
        transaction.AccountId,
        transaction.CategoryId,
        transaction.Amount,
        transaction.Date,
        transaction.Description,
        db.Transfers
            .Where(transfer => transfer.OutgoingTransactionId == transaction.Id
                || transfer.IncomingTransactionId == transaction.Id)
            .Select(transfer => (Guid?)transfer.Id)
            .FirstOrDefault());
}
