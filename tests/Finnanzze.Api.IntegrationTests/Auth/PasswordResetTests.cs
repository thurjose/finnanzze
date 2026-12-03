using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Auth;

public sealed partial class PasswordResetTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string NewPassword = "a brand new password";

    [Fact]
    public async Task Link_ChangesThePasswordOnce_AndKeepsThe2FA()
    {
        await EnableTwoFactorAsync();
        using var stranger = Factory.CreateBrowser();

        using var forgot = await ForgotAsync(stranger, ApiFactory.Email);
        forgot.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var (userId, token) = ReadLink();

        using var reset = await ResetAsync(stranger, userId, token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var again = await ResetAsync(stranger, userId, token);
        await again.ShouldFailAsync(HttpStatusCode.BadRequest, "auth.invalid_reset_link");

        using var login = await stranger.PostAsJsonAsync(
            "/api/auth/login", new { email = ApiFactory.Email, password = NewPassword, keepSignedIn = false }, CancellationToken);
        (await login.ReadAsync<LoginResponse>(HttpStatusCode.OK)).Status.Should().Be(LoginStatus.TwoFactorRequired);
    }

    [Fact]
    public async Task UnknownEmail_GetsTheSameAnswer_AndNoEmailIsSent()
    {
        using var stranger = Factory.CreateBrowser();

        using var response = await ForgotAsync(stranger, "nobody@finnanzze.example");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task WithoutEmail_TheSessionDoesNotOfferIt_AndNothingIsSent()
    {
        Factory.Emails.IsAvailable = false;
        using var stranger = Factory.CreateBrowser();

        var session = await stranger.GetFromJsonAsync<SessionResponse>("/api/auth/session", ApiAssertions.Json, CancellationToken);
        using var response = await ForgotAsync(stranger, ApiFactory.Email);

        session!.CanResetByEmail.Should().BeFalse();
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Emails.Sent.Should().BeEmpty();
    }

    [Theory]
    [InlineData("not base64!")]
    [InlineData("dGFtcGVyZWQ")]
    public async Task ForgedToken_IsRefused(string token)
    {
        using var stranger = Factory.CreateBrowser();

        using var response = await ResetAsync(stranger, UserId, token);

        await response.ShouldFailAsync(HttpStatusCode.BadRequest, "auth.invalid_reset_link");
    }

    [Fact]
    public async Task ShortPassword_IsRefused_BeforeTheTokenIsUsed()
    {
        using var stranger = Factory.CreateBrowser();
        using var forgot = await ForgotAsync(stranger, ApiFactory.Email);
        var (userId, token) = ReadLink();

        using var response = await stranger.PostAsJsonAsync(
            "/api/auth/reset-password", new { userId, token, newPassword = "short" }, CancellationToken);

        await response.ShouldRejectFieldAsync("newPassword", "auth.invalid_password");
        using var reset = await ResetAsync(stranger, userId, token);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private (Guid UserId, string Token) ReadLink()
    {
        var (recipient, message) = Factory.Emails.Sent.Should().ContainSingle().Subject;
        recipient.Should().Be(ApiFactory.Email);
        var match = LinkPattern().Match(message.Url);
        match.Success.Should().BeTrue(message.Url);
        return (Guid.Parse(match.Groups[1].Value), match.Groups[2].Value);
    }

    private async Task EnableTwoFactorAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await users.FindByIdAsync(UserId.ToString());

        // The sign-in only asks for the code when there is an authenticator key
        await users.ResetAuthenticatorKeyAsync(user!);
        await users.SetTwoFactorEnabledAsync(user!, enabled: true);
    }

    private static Task<HttpResponseMessage> ForgotAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/auth/forgot-password", new { email }, CancellationToken);

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client, Guid userId, string token) =>
        client.PostAsJsonAsync("/api/auth/reset-password", new { userId, token, newPassword = NewPassword }, CancellationToken);

    [GeneratedRegex(@"^/reset-password\?user=([0-9a-f-]+)&token=([A-Za-z0-9_-]+)$")]
    private static partial Regex LinkPattern();
}
