using Finnanzze.Api.Data;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Syncs every connection when the app starts and every 6 hours (D-060). Pluggy refreshes from the bank once a
/// day, so 6 hours catches that refresh early without calling it for nothing.
/// </summary>
public sealed partial class SyncJob(
    IServiceScopeFactory scopeFactory, TimeProvider timeProvider, IOptions<JobOptions> jobOptions,
    IOptions<PluggyOptions> pluggyOptions, ILogger<SyncJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!jobOptions.Value.Enabled || !pluggyOptions.Value.IsConfigured)
        {
            return;
        }

        using var timer = new PeriodicTimer(Interval, timeProvider);
        do
        {
            try
            {
                await SyncAllAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // One failed round must not stop the next ones, nor the app: an exception out of here stops the host
                LogFailed(logger, exception.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SyncAllAsync(CancellationToken cancellationToken)
    {
        List<(Guid Id, Guid UserId)> connections;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();
            connections = (await db.BankConnections.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter])
                    .Select(connection => new { connection.Id, connection.UserId })
                    .ToListAsync(cancellationToken))
                .ConvertAll(connection => (connection.Id, connection.UserId));
        }

        // Each connection runs in its own scope, as its owner, so the owner filters protect the other users
        foreach (var (id, userId) in connections)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<JobUser>().Id = userId;
                var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();
                var connection = await db.BankConnections.SingleAsync(item => item.Id == id, cancellationToken);
                await scope.ServiceProvider.GetRequiredService<BankImporter>().SyncAsync(connection, SyncTrigger.Job, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                // A bug in one connection never keeps the others from syncing
                LogFailed(logger, exception.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The Pluggy sync failed with {ErrorType}")]
    private static partial void LogFailed(ILogger logger, string errorType);
}
