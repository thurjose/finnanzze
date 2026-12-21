using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Domain.Rules;

namespace Finnanzze.Api.Features.Rules;

/// <summary>
/// Keeps Pluggy's category tree in memory for 24 hours: it is the same for everyone and rarely changes, and the
/// mapping screen and every sync need it. A failure is not kept, so the next call tries again.
/// </summary>
public sealed class PluggyCategoryCatalogue(TimeProvider time) : IDisposable
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private readonly SemaphoreSlim _lock = new(1, 1);
    private IReadOnlyList<PluggyCategory>? _categories;
    private DateTimeOffset _expiresAt;

    /// <param name="load">Reads the tree from Pluggy, only when the copy in memory is missing or old.</param>
    /// <param name="cancellationToken">Cancels the wait and the call.</param>
    public async Task<IReadOnlyList<PluggyCategory>> GetAsync(
        Func<Task<IReadOnlyList<PluggyCategory>>> load, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_categories is null || time.GetUtcNow() >= _expiresAt)
            {
                _categories = await load();
                _expiresAt = time.GetUtcNow() + Lifetime;
            }

            return _categories;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Drops the copy in memory, so the next call reads Pluggy again.</summary>
    public void Forget() => _categories = null;

    public void Dispose() => _lock.Dispose();

    public static PluggyCategoryNode ToNode(PluggyCategory category) =>
        new(category.Id, category.Description, string.IsNullOrEmpty(category.ParentId) ? null : category.ParentId);
}
