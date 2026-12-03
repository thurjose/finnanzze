using Finnanzze.Domain.Common;

namespace Finnanzze.Api.Features.Auth;

/// <summary>A device that already signed in. The database keeps only a hash of its cookie (D-109).</summary>
public sealed class KnownDevice : Entity
{
    public const int DescriptionMaxLength = 100;

    // Used by EF Core when it loads a device from the database
    private KnownDevice()
    {
    }

    public KnownDevice(Guid userId, string tokenHash, string description, DateTimeOffset now)
    {
        UserId = userId;
        TokenHash = tokenHash;
        Description = description;
        LastSignInAt = now;
    }

    public string TokenHash { get; private set; } = "";

    public string Description { get; private set; } = "";

    public DateTimeOffset LastSignInAt { get; private set; }

    public void SignedIn(DateTimeOffset now) => LastSignInAt = now;
}
