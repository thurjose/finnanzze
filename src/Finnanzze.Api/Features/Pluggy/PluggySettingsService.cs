using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>The end date of the Client Secret, which only the user knows (D-113). The secret itself never comes here.</summary>
public sealed class PluggySettingsService(FinnanzzeDbContext db, ICurrentUser currentUser)
{
    public async Task<PluggySettingsResponse> GetAsync(CancellationToken cancellationToken) =>
        new((await db.PluggySettings.SingleOrDefaultAsync(cancellationToken))?.ClientSecretExpiresOn);

    /// <summary>Creates the row on first use. A date in the past is accepted: the notice simply comes at once.</summary>
    public async Task<PluggySettingsResponse> UpdateAsync(UpdatePluggySettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await db.PluggySettings.SingleOrDefaultAsync(cancellationToken);

        if (settings is null)
        {
            settings = PluggySettings.Create(currentUser.Id);
            settings.ChangeSecretExpiry(request.ClientSecretExpiresOn);
            db.Add(settings);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return new(settings.ClientSecretExpiresOn);
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Another request created the row first, so this one updates it
                db.ChangeTracker.Clear();
                settings = await db.PluggySettings.SingleAsync(cancellationToken);
            }
        }

        settings.ChangeSecretExpiry(request.ClientSecretExpiresOn);
        await db.SaveChangesAsync(cancellationToken);
        return new(settings.ClientSecretExpiresOn);
    }
}
