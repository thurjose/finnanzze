using Finnanzze.Api.Data;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Review;

/// <summary>
/// Turns a manual transaction and the imported one that stands for it into one (D-068), in the import and in the
/// review. The imported row stays and the manual one is deleted. The caller saves.
/// </summary>
public sealed class TransactionMerger(FinnanzzeDbContext db, TimeProvider timeProvider)
{
    /// <returns>The error that kept both unchanged, or null when they were merged.</returns>
    public async Task<DomainError?> MergeAsync(Transaction manual, Transaction imported, CancellationToken cancellationToken)
    {
        Guid[] ids = [manual.Id, imported.Id];
        var transfers = await db.Transfers
            .Where(transfer => ids.Contains(transfer.OutgoingTransactionId) || ids.Contains(transfer.IncomingTransactionId))
            .ToListAsync(cancellationToken);
        var manualTransfer = transfers.Find(transfer => IsSide(transfer, manual.Id));

        // The imported one cannot take the place of the manual one in a transfer while it is a side of another
        if (manualTransfer is not null && transfers.Exists(transfer => IsSide(transfer, imported.Id)))
        {
            return ReviewErrors.InvalidMerge;
        }

        if (ManualMatching.Merge(manual, imported, timeProvider.GetUtcNow()) is { } error)
        {
            return error;
        }

        if (manualTransfer is not null)
        {
            manualTransfer.ReplaceSide(manual.Id, imported.Id);

            // Money that enters the card by transfer pays a bill, and is not part of the purchases of one
            if (manualTransfer.IncomingTransactionId == imported.Id)
            {
                imported.AssignToBill(null);
            }
        }

        // A soft delete (SaveEntityInterceptor): the row stays, out of every list and total
        db.Remove(manual);
        return null;
    }

    private static bool IsSide(Transfer transfer, Guid transactionId) =>
        transfer.OutgoingTransactionId == transactionId || transfer.IncomingTransactionId == transactionId;
}
