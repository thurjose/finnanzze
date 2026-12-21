using System.Globalization;

namespace Finnanzze.Domain.Notifications;

/// <summary>
/// When to warn about the Pluggy connections and credentials (D-071, D-113). Each rule answers with the notice and
/// its key, or null. The key names the event, so a job that checks every 6 hours never repeats a notice, and the
/// rules use windows instead of exact days, so a server that was off on the day still warns.
/// </summary>
public static class SyncNotices
{
    public const int FirstWarningDays = 30;
    public const int LastWarningDays = 7;

    /// <summary>Pluggy refreshes once a day, so two days without news means something stopped.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(48);

    /// <summary>Which warning an end date calls for today.</summary>
    /// <returns>
    /// 30 or 7 inside that window (the last day itself still counts as valid), 0 from the day after on, and null
    /// while it is still far.
    /// </returns>
    public static int? ExpiryStage(DateOnly expiresOn, DateOnly today) =>
        (expiresOn.DayNumber - today.DayNumber) switch
        {
            < 0 => 0,
            <= LastWarningDays => LastWarningDays,
            <= FirstWarningDays => FirstWarningDays,
            _ => null,
        };

    /// <summary>
    /// The authorization of one connection: 30 and 7 days before its last day and once it has come. The date is in
    /// the key, so renewing the authorization with a new date warns again in the next year.
    /// </summary>
    public static Notification? ForAuthorization(
        Guid userId, Guid connectionId, string connectionName, DateOnly expiresOn, DateOnly today) =>
        ExpiryStage(expiresOn, today) switch
        {
            null => null,
            0 => Notification.ForSync(
                userId,
                NotificationType.AuthorizationExpired,
                $"{NotificationType.AuthorizationExpired}:{connectionId}:{Day(expiresOn)}",
                connectionName,
                expiresOn),
            var days => Notification.ForSync(
                userId,
                NotificationType.AuthorizationExpiring,
                $"{NotificationType.AuthorizationExpiring}:{connectionId}:{Day(expiresOn)}:{days}",
                connectionName,
                expiresOn),
        };

    /// <summary>
    /// The Client Secret, 30 and 7 days before its last day. There is no notice of its own for a secret that has
    /// already ended, so a date in the past gets the last warning, once.
    /// </summary>
    public static Notification? ForClientSecret(Guid userId, DateOnly? expiresOn, DateOnly today)
    {
        if (expiresOn is not { } date || ExpiryStage(date, today) is not { } stage)
        {
            return null;
        }

        var days = stage == 0 ? LastWarningDays : stage;
        return Notification.ForSync(
            userId,
            NotificationType.ClientSecretExpiring,
            $"{NotificationType.ClientSecretExpiring}:{Day(date)}:{days}",
            "",
            date);
    }

    /// <summary>
    /// Since when a connection has had no new data, when that is more than 48 hours ago: the older of the last
    /// refresh at Pluggy and the last sync of the app, or the day it was added when it never synced.
    /// </summary>
    public static DateTimeOffset? StaleSince(
        DateTimeOffset createdAt, DateTimeOffset? lastSyncedAt, DateTimeOffset? pluggyUpdatedAt, DateTimeOffset now)
    {
        var since = lastSyncedAt is not { } synced
            ? createdAt
            : pluggyUpdatedAt is { } updated && updated < synced ? updated : synced;

        return now - since > StaleAfter ? since : null;
    }

    /// <summary>
    /// A connection without new data. The instant it stopped is in the key, so one stop warns once, however many
    /// rounds it lasts, and the next stop, after new data, warns again. The day of the last data is shown in the
    /// time zone given, São Paulo in the app (D-044). Once the authorization has ended, its own notice already
    /// explains why nothing comes, so this one stays quiet (D-115).
    /// </summary>
    public static Notification? ForStale(
        Guid userId,
        Guid connectionId,
        string connectionName,
        DateOnly consentExpiresOn,
        DateTimeOffset createdAt,
        DateTimeOffset? lastSyncedAt,
        DateTimeOffset? pluggyUpdatedAt,
        DateTimeOffset now,
        TimeZoneInfo timeZone)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        if (ExpiryStage(consentExpiresOn, today) == 0
            || StaleSince(createdAt, lastSyncedAt, pluggyUpdatedAt, now) is not { } since)
        {
            return null;
        }

        return Notification.ForSync(
            userId,
            NotificationType.SyncStale,
            $"{NotificationType.SyncStale}:{connectionId}:{since.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)}",
            connectionName,
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(since, timeZone).DateTime));
    }

    /// <summary>The last sync failed: at most once a day for each connection and error code.</summary>
    public static Notification? ForFailure(
        Guid userId, Guid connectionId, string connectionName, string? lastError, DateOnly today) =>
        string.IsNullOrEmpty(lastError)
            ? null
            : Notification.ForSync(
                userId,
                NotificationType.SyncFailed,
                $"{NotificationType.SyncFailed}:{connectionId}:{lastError}:{Day(today)}",
                connectionName,
                date: null);

    private static string Day(DateOnly date) => date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
}
