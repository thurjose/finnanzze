namespace Finnanzze.Domain.Sync;

/// <summary>
/// What the instance knows about its Pluggy credentials. The secret itself stays in the environment (D-054);
/// only the day it ends is kept, typed by the user, for the notices 30 and 7 days before (D-113).
/// </summary>
public sealed class PluggySettings : Common.Entity
{
    // Used by EF Core when it loads the settings from the database
    private PluggySettings()
    {
    }

    /// <summary>Last day of the Client Secret, which lasts 180 days (D-111), or null while the user has not said.</summary>
    public DateOnly? ClientSecretExpiresOn { get; private set; }

    public static PluggySettings Create(Guid userId) => new() { UserId = userId };

    public void ChangeSecretExpiry(DateOnly? expiresOn) => ClientSecretExpiresOn = expiresOn;
}
