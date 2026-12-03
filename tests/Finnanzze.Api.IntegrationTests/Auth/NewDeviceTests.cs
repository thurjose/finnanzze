using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Domain.Notifications;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Auth;

public sealed class NewDeviceTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string IPhoneSafari =
        "Mozilla/5.0 (iPhone; CPU iPhone OS 26_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/26.1 Mobile/15E148 Safari/604.1";

    [Fact]
    public async Task FirstDevice_IsNotWarned()
    {
        (await ListAsync()).Should().BeEmpty();
        Factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task AnotherDevice_IsWarnedOnce_WithTheBrowserAndTheSystem()
    {
        using var phone = Factory.CreateBrowser();
        phone.DefaultRequestHeaders.UserAgent.ParseAdd(IPhoneSafari);

        await SignInAsync(phone, ApiFactory.Email);
        using var logout = await phone.PostAsync("/api/auth/logout", null, CancellationToken);
        await SignInAsync(phone, ApiFactory.Email);

        (await ListAsync()).Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = NotificationType.NewDevice,
            Topic = NotificationTopic.NewDevice,
            Subject = "Safari · iPhone",
        });
        Factory.Emails.Sent.Should().ContainSingle().Which.Recipient.Should().Be(ApiFactory.Email);
    }

    [Fact]
    public async Task DeviceCookie_IsHttpOnly_AndLastsMoreThanTheSession()
    {
        using var browser = Factory.CreateBrowser();

        using var response = await browser.PostAsJsonAsync(
            "/api/auth/login", new { email = ApiFactory.Email, password = ApiFactory.Password, keepSignedIn = false }, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cookie = response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith("finnanzze.known=", StringComparison.Ordinal));
        cookie.Should().Contain("httponly").And.Contain("samesite=strict").And.Contain("max-age=34560000");
    }

    private async Task<NotificationResponse[]> ListAsync() =>
        (await Client.GetFromJsonAsync<NotificationResponse[]>("/api/notifications", ApiAssertions.Json, CancellationToken))!;
}
