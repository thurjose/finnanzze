using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Transactions;

/// <summary>Links the two sides of a transfer, so neither counts as income or expense.</summary>
public sealed class Transfer : Entity
{
    // Used by EF Core when it loads a transfer from the database
    private Transfer()
    {
    }

    public Guid OutgoingTransactionId { get; private set; }

    public Guid IncomingTransactionId { get; private set; }

    /// <summary>The bill that this transfer pays, in whole or in part.</summary>
    public Guid? PaidBillId { get; private set; }

    public static Result<Transfer> Create(Transaction outgoing, Transaction incoming, Guid? paidBillId = null)
    {
        if (outgoing.UserId != incoming.UserId)
        {
            return Result.Failure<Transfer>(TransferErrors.DifferentUsers);
        }

        if (outgoing.AccountId == incoming.AccountId)
        {
            return Result.Failure<Transfer>(TransferErrors.SameAccount);
        }

        if (outgoing.Amount >= 0 || incoming.Amount != -outgoing.Amount)
        {
            return Result.Failure<Transfer>(TransferErrors.AmountsDoNotMatch);
        }

        return Result.Success(new Transfer
        {
            UserId = outgoing.UserId,
            OutgoingTransactionId = outgoing.Id,
            IncomingTransactionId = incoming.Id,
            PaidBillId = paidBillId,
        });
    }

    /// <summary>
    /// Puts another transaction in the place of one side, when an imported transaction replaces the manual one
    /// (D-068). The amount and the account are the same, so the transfer still adds up.
    /// </summary>
    /// <returns>True when the transaction was a side of this transfer.</returns>
    public bool ReplaceSide(Guid transactionId, Guid replacementId)
    {
        if (OutgoingTransactionId == transactionId)
        {
            OutgoingTransactionId = replacementId;
            return true;
        }

        if (IncomingTransactionId == transactionId)
        {
            IncomingTransactionId = replacementId;
            return true;
        }

        return false;
    }
}
