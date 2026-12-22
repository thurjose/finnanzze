namespace Finnanzze.Domain.Sync;

/// <summary>
/// A pair the user said is not a transfer, so the review stops suggesting it (D-011). The review itself is not
/// stored: it is worked out from the transactions on each request (D-114).
/// </summary>
public sealed class DismissedTransfer : Common.Entity
{
    // Used by EF Core when it loads a pair from the database
    private DismissedTransfer()
    {
    }

    public Guid OutgoingId { get; private set; }

    public Guid IncomingId { get; private set; }

    public static DismissedTransfer Create(Guid userId, Guid outgoingId, Guid incomingId) =>
        new() { UserId = userId, OutgoingId = outgoingId, IncomingId = incomingId };
}
