using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Notifications;

/// <summary>
/// A notice in the app. It keeps the values and not the text, so each language writes it in its own words.
/// </summary>
public sealed class Notification : Entity
{
    // Used by EF Core when it loads a notice from the database
    private Notification()
    {
    }

    public NotificationType Type { get; private set; }

    public NotificationTopic Topic => Type.Topic();

    /// <summary>The same event always has the same key, so a job that runs twice does not repeat the notice.</summary>
    public string Key { get; private set; } = "";

    /// <summary>What the notice is about: the name of a card or the description of a device.</summary>
    public string Subject { get; private set; } = "";

    public decimal? Amount { get; private set; }

    public DateOnly? Date { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public static Notification ForBill(
        Guid userId, NotificationType type, Guid billId, string cardName, decimal amount, DateOnly date) =>
        new()
        {
            UserId = userId,
            Type = type,
            Key = $"{type}:{billId}",
            Subject = cardName,
            Amount = amount,
            Date = date,
        };

    public static Notification ForNewDevice(Guid userId, string device) =>
        new()
        {
            UserId = userId,
            Type = NotificationType.NewDevice,
            // Each sign-in on a new device is a notice of its own
            Key = $"{NotificationType.NewDevice}:{Guid.CreateVersion7()}",
            Subject = device,
        };

    /// <summary>A notice about a Pluggy connection or credential, whose key <see cref="SyncNotices"/> builds.</summary>
    internal static Notification ForSync(Guid userId, NotificationType type, string key, string subject, DateOnly? date) =>
        new()
        {
            UserId = userId,
            Type = type,
            Key = key,
            Subject = subject,
            Date = date,
        };

    public void MarkAsRead(DateTimeOffset now) => ReadAt ??= now;
}
