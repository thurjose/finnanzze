using System.Collections.Concurrent;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Lets one sync of a connection run at a time. The job, the webhook and the buttons of the settings can start one
/// together, and two imports reading the same transactions before either saves would insert them twice.
/// </summary>
/// <remarks>
/// In memory, as one instance serves one person (D-006); a second instance of the app would need a lock in the
/// database instead, such as pg_advisory_lock.
/// </remarks>
public sealed class ConnectionSyncLock
{
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _locks = new();

    /// <summary>Waits for the other sync of the connection to end. Disposing the result lets the next one in.</summary>
    public async Task<IDisposable> AcquireAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        // A few connections per instance, so the semaphores are kept and never disposed
        var semaphore = _locks.GetOrAdd(connectionId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        return new Release(semaphore);
    }

    private sealed class Release(SemaphoreSlim semaphore) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                semaphore.Release();
            }
        }
    }
}
