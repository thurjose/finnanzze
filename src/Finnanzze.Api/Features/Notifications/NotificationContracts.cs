using Finnanzze.Domain.Notifications;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>A notice with its values. The app writes the text in the language of the screen.</summary>
public sealed record NotificationResponse(
    Guid Id,
    NotificationType Type,
    NotificationTopic Topic,
    string Subject,
    decimal? Amount,
    DateOnly? Date,
    DateTimeOffset CreatedAt,
    bool IsRead);

/// <param name="PushAvailable">False when the instance has no VAPID keys.</param>
/// <param name="EmailAvailable">False when the instance has no SMTP server.</param>
/// <param name="PushPublicKey">What the browser needs to subscribe, when push is available.</param>
/// <param name="Topics">Every topic, with its default when the user never changed it.</param>
public sealed record NotificationSettingsResponse(
    bool PushAvailable,
    bool EmailAvailable,
    string? PushPublicKey,
    IReadOnlyList<TopicSettingResponse> Topics);

public sealed record TopicSettingResponse(NotificationTopic Topic, bool IsEnabled, bool Push, bool Email);

public sealed record UpdateTopicSettingRequest(bool IsEnabled, bool Push, bool Email);

/// <summary>What the browser gives when it subscribes (PushSubscription.toJSON()).</summary>
public sealed record SavePushSubscriptionRequest(string Endpoint, string P256dh, string Auth);

public sealed record DeletePushSubscriptionRequest(string Endpoint);

public sealed record TestNotificationResponse(int Devices, bool Email);
