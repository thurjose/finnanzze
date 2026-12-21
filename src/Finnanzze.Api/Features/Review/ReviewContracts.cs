namespace Finnanzze.Api.Features.Review;

/// <summary>
/// What needs the user after a sync (D-113), worked out from the transactions on each request (D-114).
/// </summary>
/// <param name="Uncategorized">Imported transactions without a category and outside a transfer.</param>
/// <param name="Transfers">Pairs that look like a transfer between own accounts (D-011, D-066).</param>
/// <param name="Ambiguous">Manual and imported transactions that could be merged in more than one way (D-068).</param>
/// <param name="Unmatched">Manual transactions of synced accounts still without a pair after 5 days.</param>
/// <param name="Count">How many items wait, for the card on the home screen.</param>
public sealed record ReviewResponse(
    IReadOnlyList<ReviewTransaction> Uncategorized,
    IReadOnlyList<TransferSuggestion> Transfers,
    IReadOnlyList<AmbiguousMatch> Ambiguous,
    IReadOnlyList<ReviewTransaction> Unmatched,
    int Count);

/// <summary>A transaction in the review. IsImported is true when it came from Pluggy, false when the user typed it.</summary>
public sealed record ReviewTransaction(
    Guid Id,
    Guid AccountId,
    string AccountName,
    decimal Amount,
    string CurrencyCode,
    DateOnly Date,
    string Description,
    bool IsImported);

/// <summary>A likely transfer. SamePerson means payer and receiver have the same document, the strongest sign.</summary>
public sealed record TransferSuggestion(ReviewTransaction Outgoing, ReviewTransaction Incoming, bool SamePerson);

/// <summary>A group of the same account and amount, close in date, where the pairs are not clear.</summary>
public sealed record AmbiguousMatch(IReadOnlyList<ReviewTransaction> Imported, IReadOnlyList<ReviewTransaction> Manual);

public sealed record TransferPairRequest(Guid OutgoingId, Guid IncomingId);

public sealed record MergeRequest(Guid ManualId, Guid ImportedId);
