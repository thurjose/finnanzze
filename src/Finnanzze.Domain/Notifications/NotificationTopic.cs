namespace Finnanzze.Domain.Notifications;

/// <summary>The rows of the preferences screen (D-071, D-072). Every one of them is critical in the MVP.</summary>
public enum NotificationTopic
{
    Sync = 1,
    Authorization = 2,
    Bills = 3,
    NewDevice = 4,
}

/// <summary>What happened. Each type belongs to one topic, whose preferences decide where it goes.</summary>
public enum NotificationType
{
    SyncFailed = 1,
    AuthorizationExpiring = 2,
    AuthorizationExpired = 3,
    BillClosing = 4,
    BillDue = 5,
    NewDevice = 6,

    /// <summary>The Client Secret of Pluggy, which lasts 180 days (D-111), is about to end.</summary>
    ClientSecretExpiring = 7,

    /// <summary>A connection has gone more than 48 hours without new data (D-113).</summary>
    SyncStale = 8,
}

/// <summary>Where a notice is sent besides the app, which always shows it (D-070).</summary>
[Flags]
public enum NotificationChannels
{
    None = 0,
    Push = 1,
    Email = 2,
}

public static class NotificationTypeExtensions
{
    public static NotificationTopic Topic(this NotificationType type) => type switch
    {
        NotificationType.SyncFailed or NotificationType.SyncStale => NotificationTopic.Sync,
        NotificationType.AuthorizationExpiring or NotificationType.AuthorizationExpired
            or NotificationType.ClientSecretExpiring => NotificationTopic.Authorization,
        NotificationType.BillClosing or NotificationType.BillDue => NotificationTopic.Bills,
        NotificationType.NewDevice => NotificationTopic.NewDevice,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
