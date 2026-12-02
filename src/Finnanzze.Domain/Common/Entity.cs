namespace Finnanzze.Domain.Common;

/// <summary>Base of everything the user owns. The dates are filled in when the entity is saved.</summary>
public abstract class Entity
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public Guid UserId { get; protected set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }
}
