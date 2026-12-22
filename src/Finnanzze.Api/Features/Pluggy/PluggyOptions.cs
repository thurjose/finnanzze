namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Credentials created in the Pluggy Passport, from user-secrets in development and environment variables in
/// production (D-054). They never go to the database or to the front-end (D-113).
/// </summary>
public sealed class PluggyOptions
{
    public Uri BaseUrl { get; set; } = new("https://api.pluggy.ai");

    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
