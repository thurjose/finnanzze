using Finnanzze.Api.Data;
using Finnanzze.Domain.Notifications;
using Finnanzze.Domain.Preferences;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>
/// Saves a notice in the app and sends it through the channels the user left on (D-070, D-072). It works for a
/// given user and not for the one of the request, because jobs and the sign-in have no signed-in user yet.
/// </summary>
public sealed partial class Notifier(
    FinnanzzeDbContext db, IPushSender push, IEmailSender email, ILogger<Notifier> logger)
{
    public async Task NotifyAsync(Notification notification, CancellationToken cancellationToken)
    {
        var userId = notification.UserId;

        if (await Of(db.Notifications, userId).AnyAsync(item => item.Key == notification.Key, cancellationToken))
        {
            return;
        }

        db.Add(notification);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another job saved the same notice first, and it is the one that sends it
            db.ChangeTracker.Clear();
            return;
        }

        var setting = await Of(db.NotificationSettings, userId)
            .SingleOrDefaultAsync(item => item.Topic == notification.Topic, cancellationToken)
            ?? NotificationSetting.Default(userId, notification.Topic);
        var message = NotificationTexts.For(notification, await LanguageAsync(userId, cancellationToken));

        if (setting.Sends(NotificationChannels.Push))
        {
            await PushAsync(userId, message, cancellationToken);
        }

        if (setting.Sends(NotificationChannels.Email))
        {
            await EmailAsync(userId, message, cancellationToken);
        }
    }

    /// <summary>Sends through every channel available, whatever the settings, to check that they work.</summary>
    public async Task<(int Devices, bool Email)> TestAsync(Guid userId, CancellationToken cancellationToken)
    {
        var message = NotificationTexts.Test(await LanguageAsync(userId, cancellationToken));
        return (await PushAsync(userId, message, cancellationToken), await EmailAsync(userId, message, cancellationToken));
    }

    public async Task<LanguagePreference> LanguageAsync(Guid userId, CancellationToken cancellationToken) =>
        await Of(db.UserPreferences, userId).Select(item => (LanguagePreference?)item.Language)
            .SingleOrDefaultAsync(cancellationToken) ?? LanguagePreference.Auto;

    /// <returns>How many devices received it.</returns>
    private async Task<int> PushAsync(Guid userId, OutgoingMessage message, CancellationToken cancellationToken)
    {
        if (!push.IsAvailable)
        {
            return 0;
        }

        var sent = 0;

        foreach (var subscription in await Of(db.PushSubscriptions, userId).ToListAsync(cancellationToken))
        {
            try
            {
                switch (await push.SendAsync(subscription, message, cancellationToken))
                {
                    case PushResult.Sent:
                        sent++;
                        break;
                    case PushResult.Gone:
                        // The browser forgot it, so the app offers to turn push on again on that device
                        db.Remove(subscription);
                        break;
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or Lib.Net.Http.WebPush.PushServiceClientException or TaskCanceledException)
            {
                // Only the kind of error: the address of the subscription identifies the device (D-090)
                LogPushFailed(logger, exception.GetType().Name);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return sent;
    }

    private async Task<bool> EmailAsync(Guid userId, OutgoingMessage message, CancellationToken cancellationToken)
    {
        if (!email.IsAvailable
            || await db.Users.Where(user => user.Id == userId).Select(user => user.Email)
                .SingleOrDefaultAsync(cancellationToken) is not { } address)
        {
            return false;
        }

        try
        {
            await email.SendAsync(address, message, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is IOException or MailKit.Net.Smtp.SmtpCommandException or MailKit.Net.Smtp.SmtpProtocolException or MailKit.Security.AuthenticationException or System.Net.Sockets.SocketException or OperationCanceledException)
        {
            LogEmailFailed(logger, exception.GetType().Name);
            return false;
        }
    }

    [LoggerMessage(LogLevel.Warning, "Push delivery failed with {ErrorType}")]
    private static partial void LogPushFailed(ILogger logger, string errorType);

    [LoggerMessage(LogLevel.Warning, "Email delivery failed with {ErrorType}")]
    private static partial void LogEmailFailed(ILogger logger, string errorType);

    private static IQueryable<T> Of<T>(DbSet<T> set, Guid userId)
        where T : Domain.Common.Entity =>
        set.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter]).Where(item => item.UserId == userId);
}
