using AwesomeAssertions;
using Finnanzze.Domain.Notifications;
using Xunit;

namespace Finnanzze.Domain.Tests.Notifications;

public class NotificationSettingTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Default_IsOnInBothChannels()
    {
        var setting = NotificationSetting.Default(UserId, NotificationTopic.Bills);

        setting.IsEnabled.Should().BeTrue();
        setting.Channels.Should().Be(NotificationChannels.Push | NotificationChannels.Email);
    }

    [Fact]
    public void Update_WhenOnWithoutAChannel_Fails()
    {
        var setting = NotificationSetting.Default(UserId, NotificationTopic.Bills);

        setting.Update(isEnabled: true, NotificationChannels.None).Should().Be(NotificationErrors.NoChannel);

        setting.Channels.Should().Be(NotificationChannels.Push | NotificationChannels.Email);
    }

    [Fact]
    public void Update_CanTurnOffACriticalNotice()
    {
        var setting = NotificationSetting.Default(UserId, NotificationTopic.NewDevice);

        setting.Update(isEnabled: false, NotificationChannels.Email).Should().BeNull();

        setting.IsEnabled.Should().BeFalse();
        setting.Sends(NotificationChannels.Email).Should().BeFalse();
    }

    [Fact]
    public void Sends_OnlyThroughTheChosenChannels()
    {
        var setting = NotificationSetting.Default(UserId, NotificationTopic.Sync);
        setting.Update(isEnabled: true, NotificationChannels.Push);

        setting.Sends(NotificationChannels.Push).Should().BeTrue();
        setting.Sends(NotificationChannels.Email).Should().BeFalse();
    }
}
