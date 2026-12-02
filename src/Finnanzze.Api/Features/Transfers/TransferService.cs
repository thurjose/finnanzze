using Finnanzze.Api.Data;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Transfers;

public sealed class TransferService(FinnanzzeDbContext db, TransferUndoer transferUndoer)
{
    /// <summary>Marks two existing transactions as the two sides of a transfer.</summary>
    public async Task<Result<TransferResponse>> CreateAsync(
        CreateTransferRequest request, CancellationToken cancellationToken)
    {
        Guid[] ids = [request.OutgoingTransactionId, request.IncomingTransactionId];
        var transactions = await db.Transactions.Where(item => ids.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        if (!transactions.TryGetValue(request.OutgoingTransactionId, out var outgoing)
            || !transactions.TryGetValue(request.IncomingTransactionId, out var incoming))
        {
            return Result.Failure<TransferResponse>(TransactionErrors.NotFound);
        }

        var isLinked = await db.Transfers.AnyAsync(
            item => ids.Contains(item.OutgoingTransactionId) || ids.Contains(item.IncomingTransactionId),
            cancellationToken);

        if (isLinked)
        {
            return Result.Failure<TransferResponse>(TransferErrors.AlreadyLinked);
        }

        var transfer = Transfer.Create(outgoing, incoming);

        if (!transfer.IsSuccess)
        {
            return Result.Failure<TransferResponse>(transfer.Error);
        }

        // Money that enters the card by transfer pays a bill, and is not part of the purchases of one
        incoming.AssignToBill(null);
        db.Add(transfer.Value);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(new TransferResponse(transfer.Value.Id, outgoing.Id, incoming.Id));
    }

    /// <summary>Undoes the link. The two transactions stay and count as income and expense again.</summary>
    /// <returns>The error that prevented it, or null when the transfer was undone.</returns>
    public async Task<DomainError?> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await db.Transfers.SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is not { } transfer)
        {
            return TransferErrors.NotFound;
        }

        await transferUndoer.UndoAsync(transfer, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }
}
