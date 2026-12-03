using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Features;

public sealed class NotificationsApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Endpoint = "https://push.example/device-1";

    private static readonly DateOnly Today = TimeProvider.System.Today();

    private readonly Account _card = Account.Create(UserId, "Cartão B", AccountType.CreditCard, "BRL", 0m).Value;
    private readonly Account _bank = Account.Create(UserId, "Bank", AccountType.Checking, "BRL", 1000m).Value;

    [Fact]
    public async Task Settings_StartWithEveryTopicOn_InBothChannels()
    {
        var settings = await GetSettingsAsync();

        settings.PushAvailable.Should().BeTrue();
        settings.EmailAvailable.Should().BeTrue();
        settings.PushPublicKey.Should().Be("test-public-key");
        settings.Topics.Should().HaveCount(4).And.OnlyContain(topic => topic.IsEnabled && topic.Push && topic.Email);
    }

    [Fact]
    public async Task Settings_RefuseATopicWithoutChannels_AndKeepTheChannelsWhenTurnedOff()
    {
        using var noChannel = await UpdateSettingAsync("bills", isEnabled: true, push: false, email: false);
        await noChannel.ShouldFailAsync(HttpStatusCode.BadRequest, "notification.no_channel");

        using var off = await UpdateSettingAsync("bills", isEnabled: false, push: true, email: false);
        (await off.ReadAsync<TopicSettingResponse>(HttpStatusCode.OK))
            .Should().Be(new TopicSettingResponse(NotificationTopic.Bills, false, true, false));
        (await GetSettingsAsync()).Topics.Single(topic => topic.Topic == NotificationTopic.Bills).IsEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task BillAboutToClose_IsWarnedOnce_InTheAppByPushAndByEmail()
    {
        var bill = await StartWithPurchaseAsync(-150m);
        await SubscribeAsync(Endpoint);

        await RemindAsync(bill.ClosingDate.AddDays(-2));
        await RemindAsync(bill.ClosingDate.AddDays(-1));

        var notice = (await ListAsync()).Should().ContainSingle().Subject;
        notice.Should().BeEquivalentTo(new
        {
            Type = NotificationType.BillClosing,
            Topic = NotificationTopic.Bills,
            Subject = "Cartão B",
            Amount = 150m,
            Date = bill.ClosingDate,
            IsRead = false,
        });
        Factory.Pushes.Sent.Should().ContainSingle().Which.Endpoint.Should().Be(Endpoint);
        var email = Factory.Emails.Sent.Should().ContainSingle().Subject;
        email.Recipient.Should().Be(ApiFactory.Email);
        email.Message.Title.Should().Contain("Cartão B");
    }

    [Fact]
    public async Task BillAboutToFallDue_ShowsWhatIsMissing_AndIsNotWarnedWhenPaid()
    {
        var bill = await StartWithPurchaseAsync(-200m);
        await PayAsync(bill.Id, 50m);

        await RemindAsync(bill.DueDate.AddDays(-1));

        (await ListAsync()).Should().ContainSingle(notice => notice.Type == NotificationType.BillDue)
            .Which.Amount.Should().Be(150m);

        await ResetNotificationsAsync();
        await PayAsync(bill.Id, 150m);
        await RemindAsync(bill.DueDate);

        (await ListAsync()).Should().NotContain(notice => notice.Type == NotificationType.BillDue);
    }

    [Fact]
    public async Task TopicTurnedOff_StaysInTheApp_ButIsNotSent()
    {
        var bill = await StartWithPurchaseAsync(-150m);
        await SubscribeAsync(Endpoint);
        using var off = await UpdateSettingAsync("bills", isEnabled: false, push: true, email: true);

        await RemindAsync(bill.ClosingDate.AddDays(-1));

        (await ListAsync()).Should().ContainSingle();
        Factory.Pushes.Sent.Should().BeEmpty();
        Factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Notices_AreMarkedAsRead_OneOrAll_AndOnlyByTheirOwner()
    {
        var bill = await StartWithPurchaseAsync(-150m);
        await RemindAsync(bill.ClosingDate.AddDays(-1));
        var notice = (await ListAsync()).Single();

        var otherEmail = "other@finnanzze.example";
        await CreateOtherUserAsync(otherEmail);
        using var other = Factory.CreateBrowser();
        await SignInAsync(other, otherEmail);
        using var stranger = await other.PostAsync($"/api/notifications/{notice.Id}/read", null, CancellationToken);
        await stranger.ShouldFailAsync(HttpStatusCode.NotFound, "notification.not_found");
        (await other.GetFromJsonAsync<NotificationResponse[]>("/api/notifications", ApiAssertions.Json, CancellationToken))
            .Should().BeEmpty();

        using var read = await Client.PostAsync($"/api/notifications/{notice.Id}/read", null, CancellationToken);
        read.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ListAsync()).Single().IsRead.Should().BeTrue();

        using var all = await Client.PostAsync("/api/notifications/read", null, CancellationToken);
        all.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Test_ReachesEveryDevice_AndForgetsTheOnesTheBrowserDropped()
    {
        await SubscribeAsync(Endpoint);
        await SubscribeAsync("https://push.example/device-2");
        Factory.Pushes.Gone.Add("https://push.example/device-2");

        using var response = await Client.PostAsync("/api/notifications/test", null, CancellationToken);

        (await response.ReadAsync<TestNotificationResponse>(HttpStatusCode.OK)).Should().Be(new TestNotificationResponse(1, true));
        (await WithDbAsync(db => db.PushSubscriptions.Select(item => item.Endpoint).ToListAsync(CancellationToken)))
            .Should().Equal(Endpoint);
    }

    [Fact]
    public async Task Subscriptions_AcceptOnlyHttpsEndpoints_AndCanBeRemoved()
    {
        using var http = await Client.PutAsJsonAsync(
            "/api/push-subscriptions", new { endpoint = "http://push.example/x", p256dh = "key", auth = "auth" }, CancellationToken);
        await http.ShouldRejectFieldAsync("endpoint", "push.invalid_endpoint");

        await SubscribeAsync(Endpoint);
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/push-subscriptions")
        {
            Content = JsonContent.Create(new { endpoint = Endpoint }),
        };
        using var delete = await Client.SendAsync(request, CancellationToken);

        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await WithDbAsync(db => db.PushSubscriptions.CountAsync(CancellationToken))).Should().Be(0);
    }

    private async Task<BillResponse> StartWithPurchaseAsync(decimal amount)
    {
        await SaveAsync(_card, _bank);
        using var configure = await Client.PutAsJsonAsync(
            $"/api/credit-cards/{_card.Id}", new { limit = 5000m, closingDay = 15, dueDay = 22 }, CancellationToken);
        configure.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var purchase = await Client.PostAsJsonAsync(
            "/api/transactions",
            new { accountId = _card.Id, categoryId = (Guid?)null, amount, date = Today, description = "Store" },
            CancellationToken);
        purchase.StatusCode.Should().Be(HttpStatusCode.Created);

        var bills = await Client.GetFromJsonAsync<BillResponse[]>(
            $"/api/credit-cards/{_card.Id}/bills", ApiAssertions.Json, CancellationToken);
        return bills!.Single(bill => bill.Total > 0);
    }

    private async Task PayAsync(Guid billId, decimal amount)
    {
        using var response = await Client.PostAsJsonAsync(
            $"/api/bills/{billId}/payments",
            new { fromAccountId = _bank.Id, amount, date = Today, description = "Bill payment" },
            CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private async Task SubscribeAsync(string endpoint)
    {
        using var response = await Client.PutAsJsonAsync(
            "/api/push-subscriptions", new { endpoint, p256dh = "key", auth = "auth" }, CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private Task RemindAsync(DateOnly today) =>
        RunAsync<BillReminderService>(service => service.RunAsync(today, CancellationToken));

    private Task<int> ResetNotificationsAsync() =>
        WithDbAsync(db => db.Notifications.IgnoreQueryFilters().ExecuteDeleteAsync(CancellationToken));

    private async Task<NotificationResponse[]> ListAsync() =>
        (await Client.GetFromJsonAsync<NotificationResponse[]>("/api/notifications", ApiAssertions.Json, CancellationToken))!;

    private async Task<NotificationSettingsResponse> GetSettingsAsync() =>
        (await Client.GetFromJsonAsync<NotificationSettingsResponse>(
            "/api/notifications/settings", ApiAssertions.Json, CancellationToken))!;

    private Task<HttpResponseMessage> UpdateSettingAsync(string topic, bool isEnabled, bool push, bool email) =>
        Client.PutAsJsonAsync($"/api/notifications/settings/{topic}", new { isEnabled, push, email }, CancellationToken);
}
