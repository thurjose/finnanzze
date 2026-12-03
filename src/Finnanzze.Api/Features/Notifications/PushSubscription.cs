using Finnanzze.Domain.Common;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>
/// Where the browser of one device receives push messages. The keys come from the browser and encrypt the
/// messages, so only that device can read them.
/// </summary>
public sealed class PushSubscription : Entity
{
    public const int EndpointMaxLength = 2048;
    public const int KeyMaxLength = 256;

    // Used by EF Core when it loads a subscription from the database
    private PushSubscription()
    {
    }

    public PushSubscription(Guid userId, string endpoint, string p256dh, string auth)
    {
        UserId = userId;
        Endpoint = endpoint;
        P256dh = p256dh;
        Auth = auth;
    }

    /// <summary>Address of the push service of the browser vendor, unique per device and browser.</summary>
    public string Endpoint { get; private set; } = "";

    public string P256dh { get; private set; } = "";

    public string Auth { get; private set; } = "";

    public void Renew(string p256dh, string auth)
    {
        P256dh = p256dh;
        Auth = auth;
    }
}
