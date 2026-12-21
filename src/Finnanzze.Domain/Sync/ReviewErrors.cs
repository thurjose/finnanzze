using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Sync;

public static class ReviewErrors
{
    /// <summary>The two transactions do not make a transfer: same account, same sign, other amounts or too far apart.</summary>
    public static readonly DomainError InvalidPair = new("review.invalid_pair");

    /// <summary>The manual and the imported transaction cannot be merged (D-068).</summary>
    public static readonly DomainError InvalidMerge = new("review.invalid_merge");

    /// <summary>Only a manual transaction of an account synced by Pluggy can be kept without a pair.</summary>
    public static readonly DomainError NotManual = new("review.not_manual");
}
