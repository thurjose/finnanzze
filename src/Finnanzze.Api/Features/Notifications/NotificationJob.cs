using Finnanzze.Api.Common;
using Microsoft.Extensions.Options;

namespace Finnanzze.Api.Features.Notifications;

public sealed class JobOptions
{
    /// <summary>Off in the tests, which call the services directly instead of waiting for a timer.</summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Checks the bills and the Pluggy connections when the app starts and every 6 hours (D-038, D-109, D-113). The notices have a key, so checking
/// more than once a day never repeats one, and a server that was off in the morning still warns in the afternoon.
/// </summary>
public sealed partial class NotificationJob(
    IServiceScopeFactory scopeFactory, TimeProvider timeProvider, IOptions<JobOptions> options,
    ILogger<NotificationJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(Interval, timeProvider);

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<BillReminderService>()
                    .RunAsync(timeProvider.Today(), stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // One failed round must not stop the next ones
                LogFailed(logger, exception.GetType().Name);
            }

            // Apart from the bills, so a failure in one never keeps the other from warning
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<SyncNoticeService>()
                    .RunAsync(timeProvider.GetUtcNow(), stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogSyncNoticesFailed(logger, exception.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The bill reminders failed with {ErrorType}")]
    private static partial void LogFailed(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Error, Message = "The sync notices failed with {ErrorType}")]
    private static partial void LogSyncNoticesFailed(ILogger logger, string errorType);
}
