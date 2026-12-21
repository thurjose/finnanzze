using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Domain.Notifications;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Notifications;

public sealed class SyncNoticeServiceTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>The connections get their CreatedAt from the clock when saved, so the tests move from the real now.</summary>
    private readonly DateTimeOffset _now = DateTimeOffset.UtcNow;

    private DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_now, SaoPaulo).DateTime);

    [Fact]
    public async Task The_authorization_is_warned_30_and_7_days_before_and_when_it_ends_once_each()
    {
        await AddConnectionAsync(consentExpiresOn: Today.AddDays(30));

        await RunAsync(_now);
        await RunAsync(_now.AddHours(6));
        await RunAsync(_now.AddDays(23));
        await RunAsync(_now.AddDays(24));
        await RunAsync(_now.AddDays(30));
        await RunAsync(_now.AddDays(45));

        var notices = (await ListAsync()).Where(notice => notice.Topic == NotificationTopic.Authorization).ToList();
        notices.Select(notice => notice.Type).Should().BeEquivalentTo(
            [NotificationType.AuthorizationExpiring, NotificationType.AuthorizationExpiring, NotificationType.AuthorizationExpired]);
        notices.Should().OnlyContain(notice => notice.Subject == "Inter" && notice.Date == Today.AddDays(30) && notice.Amount == null);
        Factory.Emails.Sent.Where(email => email.Message.Title.Contains("autoriza", StringComparison.Ordinal))
            .Should().HaveCount(3).And.OnlyContain(email => email.Message.Title.StartsWith("Inter:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_client_secret_is_warned_30_and_7_days_before_and_nothing_without_a_date()
    {
        await RunAsync(_now);
        (await ListAsync()).Should().BeEmpty("the date is unknown until the user tells it");

        using var saved = await Client.PutAsJsonAsync(
            "/api/pluggy/settings", new { clientSecretExpiresOn = Today.AddDays(30) }, ApiAssertions.Json, CancellationToken);
        saved.EnsureSuccessStatusCode();

        await RunAsync(_now);
        await RunAsync(_now.AddDays(1));
        await RunAsync(_now.AddDays(23));
        await RunAsync(_now.AddDays(40));

        var notices = await ListAsync();
        notices.Should().HaveCount(2).And.OnlyContain(notice =>
            notice.Type == NotificationType.ClientSecretExpiring
            && notice.Topic == NotificationTopic.Authorization
            && notice.Date == Today.AddDays(30));
        Factory.Emails.Sent.Should().HaveCount(2)
            .And.OnlyContain(email => email.Message.Title.Contains("Client Secret", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_client_secret_date_in_the_past_warns_once()
    {
        using var saved = await Client.PutAsJsonAsync(
            "/api/pluggy/settings", new { clientSecretExpiresOn = Today.AddDays(-3) }, ApiAssertions.Json, CancellationToken);
        saved.EnsureSuccessStatusCode();

        await RunAsync(_now);
        await RunAsync(_now.AddDays(1));

        (await ListAsync()).Should().ContainSingle(notice => notice.Type == NotificationType.ClientSecretExpiring);
    }

    [Fact]
    public async Task A_connection_that_never_synced_is_stale_48_hours_after_it_was_added()
    {
        await AddConnectionAsync();

        await RunAsync(_now.AddHours(47));
        (await ListAsync()).Should().NotContain(notice => notice.Type == NotificationType.SyncStale);

        await RunAsync(_now.AddHours(49));
        await RunAsync(_now.AddHours(55));
        (await ListAsync()).Should().ContainSingle(notice => notice.Type == NotificationType.SyncStale)
            .Which.Topic.Should().Be(NotificationTopic.Sync);
    }

    [Fact]
    public async Task Data_stopped_at_Pluggy_warns_once_per_stop()
    {
        var pluggyUpdatedAt = _now.AddHours(-50);
        await AddConnectionAsync(connection => connection.RecordSuccess("UPDATED", pluggyUpdatedAt, _now.AddHours(-1)));

        await RunAsync(_now);
        await RunAsync(_now.AddHours(6));

        var stale = (await ListAsync()).Should().ContainSingle(notice => notice.Type == NotificationType.SyncStale).Subject;
        stale.Subject.Should().Be("Inter");
        stale.Date.Should().Be(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(pluggyUpdatedAt, SaoPaulo).DateTime));

        // New data arrives, and then stops again
        await ChangeConnectionAsync(connection => connection.RecordSuccess("UPDATED", _now.AddDays(1), _now.AddDays(1)));
        await RunAsync(_now.AddDays(1).AddHours(1));
        (await ListAsync()).Count(notice => notice.Type == NotificationType.SyncStale).Should().Be(1);

        await RunAsync(_now.AddDays(4));
        (await ListAsync()).Count(notice => notice.Type == NotificationType.SyncStale).Should().Be(2);
    }

    [Fact]
    public async Task A_failed_sync_warns_once_per_error_code_and_day()
    {
        await AddConnectionAsync(connection =>
        {
            connection.RecordSuccess("UPDATED", _now, _now);
            connection.RecordFailure("LOGIN_ERROR");
        });

        await RunAsync(_now);
        await RunAsync(_now.AddMinutes(1));
        (await ListAsync()).Should().ContainSingle(notice => notice.Type == NotificationType.SyncFailed)
            .Which.Subject.Should().Be("Inter");

        await ChangeConnectionAsync(connection => connection.RecordFailure("UNREACHABLE"));
        await RunAsync(_now.AddMinutes(2));
        await RunAsync(_now.AddDays(1));

        (await ListAsync()).Count(notice => notice.Type == NotificationType.SyncFailed).Should().Be(3);
        Factory.Emails.Sent.Where(email => email.Message.Title == "Inter: a sincronização falhou").Should().HaveCount(3);
    }

    [Fact]
    public async Task A_healthy_connection_warns_nothing()
    {
        await AddConnectionAsync(connection => connection.RecordSuccess("UPDATED", _now.AddHours(-20), _now));

        await RunAsync(_now.AddHours(1));

        (await ListAsync()).Should().BeEmpty();
        Factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Each_notice_goes_to_the_owner_of_the_connection()
    {
        var otherId = await CreateOtherUserAsync();
        await SaveAsync(BankConnection.Create(otherId, "Bradesco", "item-of-other", Today.AddDays(5), Today.AddDays(-30)).Value);

        await RunAsync(_now);

        (await ListAsync()).Should().BeEmpty();
        var theirs = await WithDbAsync(db => db.Notifications.IgnoreQueryFilters()
            .Where(notice => notice.UserId == otherId).ToListAsync(CancellationToken));
        theirs.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = NotificationType.AuthorizationExpiring,
            Subject = "Bradesco",
        });
        Factory.Emails.Sent.Should().ContainSingle().Which.Recipient.Should().Be("other@finnanzze.example");
    }

    private Task RunAsync(DateTimeOffset now) =>
        RunAsync<SyncNoticeService>(service => service.RunAsync(now, CancellationToken));

    private Task AddConnectionAsync(Action<BankConnection>? change = null) =>
        AddConnectionAsync(Today.AddYears(1), change);

    private async Task AddConnectionAsync(DateOnly consentExpiresOn, Action<BankConnection>? change = null)
    {
        var connection = BankConnection.Create(UserId, "Inter", "item-1", consentExpiresOn, Today.AddMonths(-12)).Value;
        change?.Invoke(connection);
        await SaveAsync(connection);
    }

    private Task<int> ChangeConnectionAsync(Action<BankConnection> change) => WithDbAsync(async db =>
    {
        change(await db.BankConnections.SingleAsync(CancellationToken));
        return await db.SaveChangesAsync(CancellationToken);
    });

    private async Task<NotificationResponse[]> ListAsync() =>
        (await Client.GetFromJsonAsync<NotificationResponse[]>("/api/notifications", ApiAssertions.Json, CancellationToken))!;
}
