using Finnanzze.Api.Data;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Transfers;

/// <summary>Undoes a transfer and, when one side is in a card, puts it back in a bill. The caller saves.</summary>
public sealed class TransferUndoer(FinnanzzeDbContext db, BillAssigner billAssigner)
{
    public async Task UndoAsync(Transfer transfer, CancellationToken cancellationToken)
    {
        var incoming = await db.Transactions.SingleAsync(
            item => item.Id == transfer.IncomingTransactionId, cancellationToken);

        db.Remove(transfer);
        await billAssigner.AssignByDateAsync(incoming.AccountId, [incoming], cancellationToken);
    }
}
