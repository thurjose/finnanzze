using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Syncs the connections whose item Pluggy said has news (D-060, D-113). It runs whenever the webhook is on, apart
/// from the switch of the timed jobs, because it only acts on a notice that arrived and verified.
/// </summary>
public sealed partial class WebhookConsumer(
    WebhookInbox inbox, IServiceScopeFactory scopeFactory, TimeProvider timeProvider, IOptions<WebhookOptions> options,
    ILogger<WebhookConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsEnabled)
        {
            return;
        }

        var reader = inbox.Reader;
        while (await reader.WaitToReadAsync(stoppingToken))
        {
            // Pluggy sends item/updated and transactions/* of the same refresh within moments, and one sync reads
            // everything, so it waits a little and merges the ids that arrived meanwhile
            await Task.Delay(options.Value.WebhookCoalesceDelay, timeProvider, stoppingToken);

            var itemIds = new HashSet<string>(StringComparer.Ordinal);
            while (reader.TryRead(out var itemId))
            {
                itemIds.Add(itemId);
            }

            foreach (var itemId in itemIds)
            {
                await SyncItemAsync(itemId, stoppingToken);
            }
        }
    }

    private async Task SyncItemAsync(string itemId, CancellationToken stoppingToken)
    {
        List<(Guid Id, Guid UserId)> connections;
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();

            // The notice has no user, so the item is looked up among every owner
            connections = (await db.BankConnections.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter])
                    .Where(connection => connection.ItemId == itemId)
                    .Select(connection => new { connection.Id, connection.UserId })
                    .ToListAsync(stoppingToken))
                .ConvertAll(connection => (connection.Id, connection.UserId));
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailed(logger, exception.GetType().Name);
            return;
        }

        if (connections.Count == 0)
        {
            // Only the fact: the item id identifies the bank connection of the user (D-090)
            LogUnknownItem(logger);
            return;
        }

        // Each connection runs in its own scope, as its owner, so the owner filters protect the other users
        foreach (var (id, userId) in connections)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<JobUser>().Id = userId;
                var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();
                var connection = await db.BankConnections.SingleOrDefaultAsync(item => item.Id == id, stoppingToken);

                // Deleted between the lookup and now
                if (connection is not null)
                {
                    await scope.ServiceProvider.GetRequiredService<BankImporter>()
                        .SyncAsync(connection, SyncTrigger.Webhook, stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // One failed connection must not stop the others, nor the next notices
                LogFailed(logger, exception.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The Pluggy webhook sync failed with {ErrorType}")]
    private static partial void LogFailed(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Information, Message = "A Pluggy webhook named an item that no connection has")]
    private static partial void LogUnknownItem(ILogger logger);
}
