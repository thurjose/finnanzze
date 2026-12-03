using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Notifications;

/// <summary>Whether a topic is on and where it goes. Without a saved row, the default applies (D-072).</summary>
public sealed class NotificationSetting : Entity
{
    private const NotificationChannels AllChannels = NotificationChannels.Push | NotificationChannels.Email;

    // Used by EF Core when it loads a setting from the database
    private NotificationSetting()
    {
    }

    public NotificationTopic Topic { get; private set; }

    public bool IsEnabled { get; private set; }

    public NotificationChannels Channels { get; private set; }

    /// <summary>The critical notices start on, in both channels.</summary>
    public static NotificationSetting Default(Guid userId, NotificationTopic topic) =>
        new() { UserId = userId, Topic = topic, IsEnabled = true, Channels = AllChannels };

    /// <returns>The error that kept the setting unchanged, or null when it was updated.</returns>
    public DomainError? Update(bool isEnabled, NotificationChannels channels)
    {
        // Turned off, the channels are kept, so turning it on again restores them
        if ((channels & AllChannels) == NotificationChannels.None || (channels & ~AllChannels) != 0)
        {
            return NotificationErrors.NoChannel;
        }

        IsEnabled = isEnabled;
        Channels = channels;
        return null;
    }

    public bool Sends(NotificationChannels channel) => IsEnabled && Channels.HasFlag(channel);
}
