namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// The webhook settings, read from the Pluggy section. The secret comes from user-secrets in development and from
/// an environment variable in production (D-054). Without it the webhook is off.
/// </summary>
public sealed class WebhookOptions
{
    /// <summary>The signing secret generated in the Pluggy Dashboard, "whsec_" followed by 64 hex digits.</summary>
    public string? WebhookSecret { get; set; }

    /// <summary>
    /// How long the consumer waits after the first notice before syncing, so the notices of the same refresh, such
    /// as item/updated and transactions/created, become one sync.
    /// </summary>
    public TimeSpan WebhookCoalesceDelay { get; set; } = TimeSpan.FromSeconds(5);

    public bool IsEnabled => !string.IsNullOrWhiteSpace(WebhookSecret);
}
