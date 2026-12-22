using Finnanzze.Api.Data;
using Finnanzze.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>
/// Warns about the Pluggy connections of every user: authorization and Client Secret ending, data stopped for
/// 48 hours and failed syncs (D-071, D-113). The rules and the keys are in <see cref="SyncNotices"/>.
/// </summary>
public sealed class SyncNoticeService(FinnanzzeDbContext db, Notifier notifier)
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public async Task RunAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, SaoPaulo).DateTime);

        // A job has no signed-in user, so it reads every owner and keeps the UserId of each row
        var connections = await db.BankConnections.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter])
            .AsNoTracking()
            .Select(connection => new
            {
                connection.Id,
                connection.UserId,
                connection.Name,
                connection.ConsentExpiresOn,
                connection.CreatedAt,
                connection.LastSyncedAt,
                connection.PluggyUpdatedAt,
                connection.LastError,
            })
            .ToListAsync(cancellationToken);

        var secrets = await db.PluggySettings.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter])
            .AsNoTracking()
            .Where(settings => settings.ClientSecretExpiresOn != null)
            .Select(settings => new { settings.UserId, settings.ClientSecretExpiresOn })
            .ToListAsync(cancellationToken);

        var notices = new List<Notification?>();

        foreach (var connection in connections)
        {
            notices.Add(SyncNotices.ForAuthorization(
                connection.UserId, connection.Id, connection.Name, connection.ConsentExpiresOn, today));
            notices.Add(SyncNotices.ForStale(
                connection.UserId, connection.Id, connection.Name, connection.ConsentExpiresOn, connection.CreatedAt,
                connection.LastSyncedAt,
                connection.PluggyUpdatedAt, now, SaoPaulo));
            notices.Add(SyncNotices.ForFailure(
                connection.UserId, connection.Id, connection.Name, connection.LastError, today));
        }

        notices.AddRange(secrets.Select(secret =>
            SyncNotices.ForClientSecret(secret.UserId, secret.ClientSecretExpiresOn, today)));

        // The notifier skips a key it already saved, so a second round in the same window sends nothing
        foreach (var notice in notices.OfType<Notification>())
        {
            await notifier.NotifyAsync(notice, cancellationToken);
        }
    }
}
