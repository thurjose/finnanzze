using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Preferences;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Finnanzze.Api.Features.Preferences;

public sealed class PreferencesService(FinnanzzeDbContext db, ICurrentUser currentUser)
{
    public async Task<PreferencesDto> GetAsync(CancellationToken cancellationToken) =>
        ToDto(await FindAsync(cancellationToken) ?? new UserPreferences(currentUser.Id));

    public async Task<PreferencesDto> UpdateAsync(PreferencesDto request, CancellationToken cancellationToken)
    {
        var preferences = await FindAsync(cancellationToken);

        if (preferences is null)
        {
            preferences = new UserPreferences(currentUser.Id);
            preferences.Update(request.Theme, request.Color, request.Language);
            db.Add(preferences);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return ToDto(preferences);
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Another request created the row first, so this one updates it
                db.ChangeTracker.Clear();
                preferences = await db.UserPreferences.SingleAsync(cancellationToken);
            }
        }

        preferences.Update(request.Theme, request.Color, request.Language);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(preferences);
    }

    private Task<UserPreferences?> FindAsync(CancellationToken cancellationToken) =>
        db.UserPreferences.SingleOrDefaultAsync(cancellationToken);

    private static PreferencesDto ToDto(UserPreferences preferences) =>
        new(preferences.Theme, preferences.Color, preferences.Language);
}
