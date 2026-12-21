using System.Net;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Tries a call to Pluggy again when it answers 429 (too many requests) or 5xx (a failure on its side), up to
/// 3 more times (D-113). It waits what the Retry-After header asks, or 1, 2 and 4 seconds when there is none.
/// </summary>
/// <remarks>
/// A 4xx other than 429 is not retried: a wrong secret or an unknown item would fail the same way again.
/// The sync runs every 6 hours, so it can afford to wait; a circuit breaker would add nothing here.
/// </remarks>
public sealed class PluggyRetryHandler : DelegatingHandler
{
    public const int MaxRetries = 3;

    // Pluggy asks for 60 seconds on a 429; more than that would hold the sync for too long
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(60);

    private readonly Func<TimeSpan, CancellationToken, Task> _wait;

    public PluggyRetryHandler()
        : this(Task.Delay)
    {
    }

    /// <summary>Lets the tests record the waits instead of sleeping.</summary>
    internal PluggyRetryHandler(Func<TimeSpan, CancellationToken, Task> wait) => _wait = wait;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (attempt == MaxRetries || !ShouldRetry(response.StatusCode))
            {
                return response;
            }

            var wait = WaitFor(response, attempt);
            response.Dispose();
            await _wait(wait, cancellationToken);
        }
    }

    private static bool ShouldRetry(HttpStatusCode status) =>
        status == HttpStatusCode.TooManyRequests || (int)status >= 500;

    private static TimeSpan WaitFor(HttpResponseMessage response, int attempt)
    {
        var retryAfter = response.Headers.RetryAfter;
        var asked = retryAfter?.Delta
            ?? (retryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : null);

        // 1, 2 and 4 seconds when Pluggy does not say how long to wait
        var wait = asked ?? TimeSpan.FromSeconds(Math.Pow(2, attempt));
        return wait < TimeSpan.Zero ? TimeSpan.Zero : wait > MaxWait ? MaxWait : wait;
    }
}
