using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>The notices and the settings of the signed-in user. Sending is up to the <see cref="Notifier"/>.</summary>
public sealed class NotificationService(
    FinnanzzeDbContext db, ICurrentUser currentUser, IPushSender push, IEmailSender email, Notifier notifier, TimeProvider timeProvider)
{
    private const int ListSize = 50;

    public Task<List<NotificationResponse>> ListAsync(CancellationToken cancellationToken) =>
        db.Notifications
            .OrderByDescending(notification => notification.CreatedAt).ThenByDescending(notification => notification.Id)
            .Take(ListSize)
            .Select(notification => new NotificationResponse(
                notification.Id,
                notification.Type,
                notification.Topic,
                notification.Subject,
                notification.Amount,
                notification.Date,
                notification.CreatedAt,
                notification.ReadAt != null))
            .ToListAsync(cancellationToken);

    public async Task<DomainError?> MarkAsReadAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await db.Notifications.SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is not { } notification)
        {
            return NotificationErrors.NotFound;
        }

        notification.MarkAsRead(timeProvider.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        foreach (var notification in await db.Notifications.Where(item => item.ReadAt == null).ToListAsync(cancellationToken))
        {
            notification.MarkAsRead(now);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<NotificationSettingsResponse> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var saved = await db.NotificationSettings.ToListAsync(cancellationToken);
        var topics = Enum.GetValues<NotificationTopic>()
            .Select(topic => ToResponse(saved.SingleOrDefault(item => item.Topic == topic)
                ?? NotificationSetting.Default(currentUser.Id, topic)))
            .ToList();

        return new NotificationSettingsResponse(push.IsAvailable, email.IsAvailable, push.PublicKey, topics);
    }

    public async Task<Result<TopicSettingResponse>> UpdateSettingAsync(
        NotificationTopic topic, UpdateTopicSettingRequest request, CancellationToken cancellationToken)
    {
        var setting = await db.NotificationSettings.SingleOrDefaultAsync(item => item.Topic == topic, cancellationToken);

        if (setting is null)
        {
            setting = NotificationSetting.Default(currentUser.Id, topic);
            db.Add(setting);
        }

        var channels = (request.Push ? NotificationChannels.Push : NotificationChannels.None)
            | (request.Email ? NotificationChannels.Email : NotificationChannels.None);

        if (setting.Update(request.IsEnabled, channels) is { } error)
        {
            return Result.Failure<TopicSettingResponse>(error);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToResponse(setting));
    }

    /// <summary>Saves the subscription of this device. Subscribing again only renews its keys.</summary>
    public async Task SavePushSubscriptionAsync(SavePushSubscriptionRequest request, CancellationToken cancellationToken)
    {
        // The endpoint is unique among everyone, as a device that changed hands moves to the new owner
        var existing = await db.PushSubscriptions.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter])
            .SingleOrDefaultAsync(item => item.Endpoint == request.Endpoint, cancellationToken);

        if (existing is not null && existing.UserId == currentUser.Id)
        {
            existing.Renew(request.P256dh, request.Auth);
        }
        else
        {
            if (existing is not null)
            {
                db.Remove(existing);
            }

            db.Add(new PushSubscription(currentUser.Id, request.Endpoint, request.P256dh, request.Auth));
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The same browser subscribed twice at once, and the first one already saved it
            db.ChangeTracker.Clear();
        }
    }

    public async Task DeletePushSubscriptionAsync(DeletePushSubscriptionRequest request, CancellationToken cancellationToken) =>
        await db.PushSubscriptions.Where(item => item.Endpoint == request.Endpoint).ExecuteDeleteAsync(cancellationToken);

    public async Task<TestNotificationResponse> TestAsync(CancellationToken cancellationToken)
    {
        var (devices, sentEmail) = await notifier.TestAsync(currentUser.Id, cancellationToken);
        return new TestNotificationResponse(devices, sentEmail);
    }

    private static TopicSettingResponse ToResponse(NotificationSetting setting) => new(
        setting.Topic,
        setting.IsEnabled,
        setting.Channels.HasFlag(NotificationChannels.Push),
        setting.Channels.HasFlag(NotificationChannels.Email));
}
