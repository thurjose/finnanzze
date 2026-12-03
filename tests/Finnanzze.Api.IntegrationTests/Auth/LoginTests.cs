using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.IntegrationTests.Features;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Auth;

public sealed class LoginTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string LoginUrl = "/api/auth/login";

    [Theory]
    [InlineData("/api/accounts")]
    [InlineData("/api/categories")]
    [InlineData("/api/transactions")]
    public async Task Data_WithoutASession_IsRefused(string url)
    {
        using var stranger = Factory.CreateBrowser();

        using var response = await stranger.GetAsync(new Uri(url, UriKind.Relative), CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.unauthenticated");
    }

    [Fact]
    public async Task Login_WithUnknownEmailOrWrongPassword_GivesTheSameAnswer()
    {
        using var stranger = Factory.CreateBrowser();

        using var unknown = await LoginAsync(stranger, "nobody@finnanzze.example", ApiFactory.Password);
        using var wrong = await LoginAsync(stranger, ApiFactory.Email, "wrong password");

        await unknown.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.invalid_credentials");
        await wrong.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.invalid_credentials");
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_IsLockedEvenWithTheRightOne()
    {
        using var stranger = Factory.CreateBrowser();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var wrong = await LoginAsync(stranger, ApiFactory.Email, "wrong password");
        }

        using var right = await LoginAsync(stranger, ApiFactory.Email, ApiFactory.Password);
        await right.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.locked_out");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SessionCookie_OnlySurvivesTheBrowser_WhenKeepSignedInIsOn(bool keepSignedIn)
    {
        using var browser = Factory.CreateBrowser();

        using var response = await LoginAsync(browser, ApiFactory.Email, ApiFactory.Password, keepSignedIn);

        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("finnanzze.session", StringComparison.Ordinal));
        cookie.Should().Contain("httponly").And.Contain("samesite=strict");
        cookie.Contains("expires=", StringComparison.Ordinal).Should().Be(keepSignedIn);
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        using var logout = await Client.PostAsync("/api/auth/logout", null, CancellationToken);

        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await ShouldBeSignedOutAsync(Client);
    }

    [Fact]
    public async Task LogoutEverywhere_EndsTheSessionsOfOtherDevices()
    {
        await using var instance = Factory.WithImmediateSessionCheck();
        using var phone = CreateBrowser(instance);
        using var computer = CreateBrowser(instance);
        await SignInAsync(phone, ApiFactory.Email);
        await SignInAsync(computer, ApiFactory.Email);

        using var logout = await phone.PostAsync("/api/auth/logout-everywhere", null, CancellationToken);

        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await ShouldBeSignedOutAsync(computer);
    }

    [Fact]
    public async Task ChangePassword_KeepsThisDevice_AndEndsTheOthers()
    {
        await using var instance = Factory.WithImmediateSessionCheck();
        using var phone = CreateBrowser(instance);
        using var computer = CreateBrowser(instance);
        await SignInAsync(phone, ApiFactory.Email);
        await SignInAsync(computer, ApiFactory.Email);

        using var wrong = await ChangePasswordAsync(phone, "wrong password");
        await wrong.ShouldFailAsync(HttpStatusCode.BadRequest, "auth.wrong_password");
        using var right = await ChangePasswordAsync(phone, ApiFactory.Password);
        right.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var stillIn = await phone.GetAsync("/api/accounts", CancellationToken);
        stillIn.StatusCode.Should().Be(HttpStatusCode.OK);
        await ShouldBeSignedOutAsync(computer);
    }

    [Fact]
    public async Task Change_WithoutTheAntiforgeryToken_IsRefused()
    {
        // Signs in normally, and then sends a request the way another site would: with cookies, without the header
        var cookies = new CookieContainerHandler();
        using var browser = Factory.CreateDefaultClient(new AntiforgeryHandler(), cookies);
        await SignInAsync(browser, ApiFactory.Email);
        using var otherSite = Factory.CreateDefaultClient(new CookieContainerHandler(cookies.Container));

        using var read = await otherSite.GetAsync("/api/accounts", CancellationToken);
        using var change = await otherSite.PostAsync("/api/auth/logout", null, CancellationToken);

        read.StatusCode.Should().Be(HttpStatusCode.OK, "the session itself is valid");
        await change.ShouldFailAsync(HttpStatusCode.BadRequest, "request.invalid_antiforgery");
    }

    [Fact]
    public async Task Login_WithTooManyAttempts_IsLimited()
    {
        await using var instance = Factory.WithWebHostBuilder(
            builder => builder.UseSetting("RateLimiting:AuthAttemptsPerMinute", "3"));
        using var stranger = CreateBrowser(instance);

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            using var allowed = await LoginAsync(stranger, "nobody@finnanzze.example", "wrong password");
            allowed.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        using var blocked = await LoginAsync(stranger, "nobody@finnanzze.example", "wrong password");
        await blocked.ShouldFailAsync(HttpStatusCode.TooManyRequests, "request.too_many");
    }

    private static Task<HttpResponseMessage> LoginAsync(
        HttpClient client, string email, string password, bool keepSignedIn = false) =>
        client.PostAsJsonAsync(LoginUrl, new { email, password, keepSignedIn }, CancellationToken);

    private static Task<HttpResponseMessage> ChangePasswordAsync(HttpClient client, string currentPassword) =>
        client.PutAsJsonAsync("/api/auth/password", new { currentPassword, newPassword = "another long password" }, CancellationToken);

    private static async Task ShouldBeSignedOutAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/accounts", CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
