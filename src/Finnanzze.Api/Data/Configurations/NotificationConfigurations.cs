using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Domain.Notifications;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class NotificationConfiguration : EntityConfiguration<Notification>
{
    public const int KeyMaxLength = 100;
    public const int SubjectMaxLength = 100;

    protected override void ConfigureEntity(EntityTypeBuilder<Notification> builder)
    {
        builder.Ignore(notification => notification.Topic);
        builder.Property(notification => notification.Key).HasMaxLength(KeyMaxLength);
        builder.Property(notification => notification.Subject).HasMaxLength(SubjectMaxLength);

        // The database is the last guard against the same notice twice, even with two jobs at once
        builder.HasIndex(notification => new { notification.UserId, notification.Key }).IsUnique();
        builder.HasIndex(notification => new { notification.UserId, notification.CreatedAt });
    }
}

public sealed class NotificationSettingConfiguration : EntityConfiguration<NotificationSetting>
{
    protected override void ConfigureEntity(EntityTypeBuilder<NotificationSetting> builder) =>
        builder.HasIndex(setting => new { setting.UserId, setting.Topic }).IsUnique();
}

public sealed class PushSubscriptionConfiguration : EntityConfiguration<PushSubscription>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.Property(subscription => subscription.Endpoint).HasMaxLength(PushSubscription.EndpointMaxLength);
        builder.Property(subscription => subscription.P256dh).HasMaxLength(PushSubscription.KeyMaxLength);
        builder.Property(subscription => subscription.Auth).HasMaxLength(PushSubscription.KeyMaxLength);
        builder.HasIndex(subscription => subscription.Endpoint).IsUnique();
    }
}

public sealed class KnownDeviceConfiguration : EntityConfiguration<KnownDevice>
{
    protected override void ConfigureEntity(EntityTypeBuilder<KnownDevice> builder)
    {
        builder.Property(device => device.TokenHash).HasMaxLength(64);
        builder.Property(device => device.Description).HasMaxLength(KnownDevice.DescriptionMaxLength);
        builder.HasIndex(device => device.TokenHash).IsUnique();
    }
}
