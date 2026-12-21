using AwesomeAssertions;
using Finnanzze.Domain.Notifications;
using Xunit;

namespace Finnanzze.Domain.Tests.Notifications;

public class SyncNoticesTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid ConnectionId = Guid.CreateVersion7();
    private static readonly DateOnly ExpiresOn = new(2027, 3, 31);
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 15, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2027-02-28", null)]
    [InlineData("2027-03-01", 30)]
    [InlineData("2027-03-23", 30)]
    [InlineData("2027-03-24", 7)]
    [InlineData("2027-03-30", 7)]
    [InlineData("2027-03-31", 7)]
    [InlineData("2027-04-01", 0)]
    [InlineData("2027-05-01", 0)]
    public void ExpiryStage_Is30Then7ThenZero_FromTheDayAfterTheLastOne(string today, int? stage) =>
        SyncNotices.ExpiryStage(ExpiresOn, Parse(today)).Should().Be(stage);

    [Theory]
    [InlineData("2027-02-28", null)]
    [InlineData("2027-03-01", NotificationType.AuthorizationExpiring)]
    [InlineData("2027-03-31", NotificationType.AuthorizationExpiring)]
    [InlineData("2027-04-01", NotificationType.AuthorizationExpired)]
    [InlineData("2027-06-01", NotificationType.AuthorizationExpired)]
    public void ForAuthorization_WarnsBeforeAndAfterTheLastDay(string today, NotificationType? type) =>
        SyncNotices.ForAuthorization(UserId, ConnectionId, "Inter", ExpiresOn, Parse(today))?.Type
            .Should().Be(type);

    [Fact]
    public void ForAuthorization_HasOneKeyPerWindow_AndTheSameKeyInsideIt()
    {
        string? KeyOn(string today) =>
            SyncNotices.ForAuthorization(UserId, ConnectionId, "Inter", ExpiresOn, Parse(today))?.Key;

        KeyOn("2027-03-01").Should().Be(KeyOn("2027-03-23"));
        KeyOn("2027-03-24").Should().Be(KeyOn("2027-03-30")).And.NotBe(KeyOn("2027-03-23"));
        KeyOn("2027-04-01").Should().Be(KeyOn("2027-04-15")).And.NotBe(KeyOn("2027-03-31"));
    }

    [Fact]
    public void ForAuthorization_WarnsAgain_AfterTheDateIsRenewed()
    {
        var before = SyncNotices.ForAuthorization(UserId, ConnectionId, "Inter", ExpiresOn, new DateOnly(2027, 3, 1))!;
        var renewed = SyncNotices.ForAuthorization(
            UserId, ConnectionId, "Inter", ExpiresOn.AddYears(1), new DateOnly(2028, 3, 1))!;

        renewed.Key.Should().NotBe(before.Key);
    }

    [Fact]
    public void ForAuthorization_CarriesTheConnectionAndTheDate_AndNoAmount()
    {
        var notice = SyncNotices.ForAuthorization(UserId, ConnectionId, "Inter", ExpiresOn, new DateOnly(2027, 3, 25))!;

        notice.Should().BeEquivalentTo(new
        {
            UserId,
            Type = NotificationType.AuthorizationExpiring,
            Topic = NotificationTopic.Authorization,
            Subject = "Inter",
            Date = (DateOnly?)ExpiresOn,
            Amount = (decimal?)null,
        });
    }

    [Theory]
    [InlineData(null, "2026-12-21", null)]
    [InlineData("2027-03-31", "2027-02-28", null)]
    [InlineData("2027-03-31", "2027-03-01", 30)]
    [InlineData("2027-03-31", "2027-03-24", 7)]
    [InlineData("2027-03-31", "2027-03-31", 7)]
    [InlineData("2026-12-01", "2026-12-21", 7)]
    public void ForClientSecret_Warns30And7DaysBefore_AndOnceForADateInThePast(string? expiresOn, string today, int? days)
    {
        var notice = SyncNotices.ForClientSecret(
            UserId, expiresOn is null ? null : Parse(expiresOn), Parse(today));

        if (days is null)
        {
            notice.Should().BeNull();
            return;
        }

        notice!.Type.Should().Be(NotificationType.ClientSecretExpiring);
        notice.Topic.Should().Be(NotificationTopic.Authorization);
        notice.Key.Should().EndWith($":{days}");
    }

    [Fact]
    public void StaleSince_IsNull_WhileTheDataIsRecent()
    {
        var since = SyncNotices.StaleSince(
            createdAt: Now.AddDays(-10), lastSyncedAt: Now.AddHours(-1), pluggyUpdatedAt: Now.AddHours(-47), Now);

        since.Should().BeNull();
    }

    [Fact]
    public void StaleSince_IsTheLastRefreshAtPluggy_WhenPluggyStopped()
    {
        var since = SyncNotices.StaleSince(
            createdAt: Now.AddDays(-10), lastSyncedAt: Now.AddHours(-1), pluggyUpdatedAt: Now.AddHours(-49), Now);

        since.Should().Be(Now.AddHours(-49));
    }

    [Fact]
    public void StaleSince_IsTheLastSync_WhenTheAppStoppedReading()
    {
        var since = SyncNotices.StaleSince(
            createdAt: Now.AddDays(-10), lastSyncedAt: Now.AddHours(-50), pluggyUpdatedAt: null, Now);

        since.Should().Be(Now.AddHours(-50));
    }

    [Theory]
    [InlineData(47, false)]
    [InlineData(49, true)]
    public void StaleSince_CountsFromTheDayItWasAdded_WhenItNeverSynced(int hoursAgo, bool stale)
    {
        var since = SyncNotices.StaleSince(createdAt: Now.AddHours(-hoursAgo), lastSyncedAt: null, pluggyUpdatedAt: null, Now);

        (since is not null).Should().Be(stale);
    }

    [Fact]
    public void ForStale_KeepsTheKey_WhileTheSameStopLasts_AndChangesIt_AfterNewData()
    {
        var pluggyUpdatedAt = Now.AddHours(-49);
        Notification? On(DateTimeOffset now, DateTimeOffset updatedAt) => SyncNotices.ForStale(
            UserId, ConnectionId, "Inter", ExpiresOn, Now.AddDays(-30), lastSyncedAt: now.AddHours(-1), updatedAt, now, SaoPaulo);

        var first = On(Now, pluggyUpdatedAt)!;
        var later = On(Now.AddHours(12), pluggyUpdatedAt)!;
        var nextStop = On(Now.AddDays(5), Now.AddDays(2))!;

        later.Key.Should().Be(first.Key);
        nextStop.Key.Should().NotBe(first.Key);
        first.Should().BeEquivalentTo(new
        {
            Type = NotificationType.SyncStale,
            Topic = NotificationTopic.Sync,
            Subject = "Inter",
            Date = (DateOnly?)new DateOnly(2026, 12, 19), // 14:00 UTC is 11:00 in São Paulo
        });
    }

    [Theory]
    [InlineData("2026-12-22", true)]
    [InlineData("2026-12-21", true)]
    [InlineData("2026-12-20", false)]
    public void ForStale_StaysQuiet_OnceTheAuthorizationHasEnded(string consentExpiresOn, bool warns)
    {
        var notice = SyncNotices.ForStale(
            UserId, ConnectionId, "Inter", Parse(consentExpiresOn), Now.AddDays(-30), lastSyncedAt: Now.AddDays(-3),
            pluggyUpdatedAt: null, Now, SaoPaulo);

        (notice is not null).Should().Be(warns, "only the notice of the authorization explains an ended one");
    }

    [Fact]
    public void ForFailure_WarnsOncePerErrorCodeAndDay()
    {
        var today = new DateOnly(2026, 12, 21);
        string? KeyOf(string? error, DateOnly day) => SyncNotices.ForFailure(UserId, ConnectionId, "Inter", error, day)?.Key;

        KeyOf(null, today).Should().BeNull();
        KeyOf("LOGIN_ERROR", today).Should().Be(KeyOf("LOGIN_ERROR", today))
            .And.NotBe(KeyOf("UNREACHABLE", today))
            .And.NotBe(KeyOf("LOGIN_ERROR", today.AddDays(1)));
        SyncNotices.ForFailure(UserId, ConnectionId, "Inter", "LOGIN_ERROR", today)!.Should().BeEquivalentTo(new
        {
            Type = NotificationType.SyncFailed,
            Topic = NotificationTopic.Sync,
            Subject = "Inter",
            Date = (DateOnly?)null,
        });
    }

    [Fact]
    public void Keys_FitTheDatabaseColumn_WithTheLongestErrorCode()
    {
        var notice = SyncNotices.ForFailure(UserId, ConnectionId, "Inter", new string('X', 40), DateOnly.MaxValue)!;

        notice.Key.Length.Should().BeLessThanOrEqualTo(100);
    }

    [Theory]
    [InlineData(NotificationType.ClientSecretExpiring, NotificationTopic.Authorization)]
    [InlineData(NotificationType.SyncStale, NotificationTopic.Sync)]
    public void NewTypes_BelongToTheirTopics(NotificationType type, NotificationTopic topic) =>
        type.Topic().Should().Be(topic);

    private static DateOnly Parse(string date) => DateOnly.ParseExact(date, "yyyy-MM-dd", null);
}
