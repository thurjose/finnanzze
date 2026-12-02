using Finnanzze.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Finnanzze.Api.Data;

/// <summary>Fills in the entity dates and turns every delete into a soft delete.</summary>
public sealed class SaveEntityInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateEntities(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();

        foreach (var entry in context.ChangeTracker.Entries<Entity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Property(entity => entity.CreatedAt).CurrentValue = now;
                    entry.Property(entity => entity.UpdatedAt).CurrentValue = now;
                    break;
                case EntityState.Modified:
                    entry.Property(entity => entity.UpdatedAt).CurrentValue = now;
                    break;
                case EntityState.Deleted:
                    entry.State = EntityState.Unchanged;
                    entry.Property(entity => entity.UpdatedAt).CurrentValue = now;
                    entry.Property(entity => entity.DeletedAt).CurrentValue = now;
                    break;
            }
        }
    }
}
