using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.IntegrationTests.Features;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Auth;

public sealed class TwoFactorTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/auth/two-factor";

    [Fact]
    public async Task Login_WithTwoFactor_OnlyOpensTheDataAfterTheCode()
    {
        var (key, _) = await EnableAsync();
        using var browser = Factory.CreateBrowser();

        (await LoginAsync(browser)).Should().Be(LoginStatus.TwoFactorRequired);
        using var tooEarly = await browser.GetAsync("/api/accounts", CancellationToken);
        tooEarly.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var wrong = await SendCodeAsync(browser, WrongCode(key));
        await wrong.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.invalid_code");

        using var right = await SendCodeAsync(browser, Totp.CurrentCode(key).Insert(3, " "));
        right.StatusCode.Should().Be(HttpStatusCode.OK);
        using var allowed = await browser.GetAsync("/api/accounts", CancellationToken);
        allowed.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Code_WithoutThePasswordStep_IsRefused()
    {
        var (key, _) = await EnableAsync();
        using var browser = Factory.CreateBrowser();

        using var response = await SendCodeAsync(browser, Totp.CurrentCode(key));

        await response.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.invalid_code");
    }

    [Fact]
    public async Task RecoveryCode_WorksOnlyOnce()
    {
        var (_, recoveryCodes) = await EnableAsync();
        recoveryCodes.Should().HaveCount(10).And.OnlyHaveUniqueItems();

        using var first = Factory.CreateBrowser();
        await LoginAsync(first);
        using var used = await SendRecoveryCodeAsync(first, recoveryCodes[0]);
        used.StatusCode.Should().Be(HttpStatusCode.OK);

        using var second = Factory.CreateBrowser();
        await LoginAsync(second);
        using var reused = await SendRecoveryCodeAsync(second, recoveryCodes[0]);
        await reused.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.invalid_code");
    }

    [Fact]
    public async Task RememberedDevice_SkipsTheCode_UntilLogoutEverywhere()
    {
        var (key, _) = await EnableAsync();
        await using var instance = Factory.WithImmediateSessionCheck();
        using var device = CreateBrowser(instance);
        await LoginAsync(device);
        using var code = await SendCodeAsync(device, Totp.CurrentCode(key), rememberDevice: true);
        code.StatusCode.Should().Be(HttpStatusCode.OK);

        using var logout = await device.PostAsync("/api/auth/logout", null, CancellationToken);
        (await LoginAsync(device)).Should().Be(LoginStatus.SignedIn);

        using var everywhere = await Client.PostAsync("/api/auth/logout-everywhere", null, CancellationToken);
        everywhere.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoginAsync(device)).Should().Be(LoginStatus.TwoFactorRequired);
    }

    [Fact]
    public async Task Enable_WithTheWrongCode_LeavesTheTwoFactorOff()
    {
        var setup = await StartAsync();

        using var response = await Client.PostAsJsonAsync($"{Url}/enable", new { code = WrongCode(setup.SharedKey) }, CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.BadRequest, "auth.wrong_two_factor_code");
        using var browser = Factory.CreateBrowser();
        (await LoginAsync(browser)).Should().Be(LoginStatus.SignedIn);
    }

    [Fact]
    public async Task Start_WithTwoFactorAlreadyOn_DoesNotReplaceTheSecretInUse()
    {
        await EnableAsync();

        using var response = await Client.PostAsync($"{Url}/start", null, CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.Conflict, "auth.two_factor_already_enabled");
    }

    [Fact]
    public async Task Disable_RequiresThePassword()
    {
        await EnableAsync();

        using var wrong = await Client.PostAsJsonAsync($"{Url}/disable", new { password = "wrong password" }, CancellationToken);
        await wrong.ShouldFailAsync(HttpStatusCode.BadRequest, "auth.wrong_password");
        using var right = await Client.PostAsJsonAsync($"{Url}/disable", new { password = ApiFactory.Password }, CancellationToken);
        right.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var browser = Factory.CreateBrowser();
        (await LoginAsync(browser)).Should().Be(LoginStatus.SignedIn);
    }

    [Fact]
    public async Task Database_NeverHoldsTheSecretOrTheRecoveryCodesAsPlainText()
    {
        var (key, recoveryCodes) = await EnableAsync();

        var stored = await WithDbAsync(db => db.UserTokens.Select(token => token.Value).ToListAsync(CancellationToken));

        stored.Should().HaveCount(2);
        string.Join(' ', stored).Should().NotContain(key).And.NotContain(recoveryCodes[0]);
    }

    private static string WrongCode(string key) => Totp.CurrentCode(key) == "000000" ? "111111" : "000000";

    private async Task<TwoFactorSetupResponse> StartAsync()
    {
        using var response = await Client.PostAsync($"{Url}/start", null, CancellationToken);
        var setup = await response.ReadAsync<TwoFactorSetupResponse>(HttpStatusCode.OK);
        setup.AuthenticatorUri.Should().StartWith("otpauth://totp/Finnanzze").And.Contain(setup.SharedKey);
        return setup;
    }

    private async Task<(string Key, IReadOnlyList<string> RecoveryCodes)> EnableAsync()
    {
        var key = (await StartAsync()).SharedKey;
        using var response = await Client.PostAsJsonAsync($"{Url}/enable", new { code = Totp.CurrentCode(key) }, CancellationToken);
        return (key, (await response.ReadAsync<RecoveryCodesResponse>(HttpStatusCode.OK)).RecoveryCodes);
    }

    private static async Task<LoginStatus> LoginAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = ApiFactory.Email, password = ApiFactory.Password, keepSignedIn = false }, CancellationToken);
        return (await response.ReadAsync<LoginResponse>(HttpStatusCode.OK)).Status;
    }

    private static Task<HttpResponseMessage> SendCodeAsync(HttpClient client, string code, bool rememberDevice = false) =>
        client.PostAsJsonAsync("/api/auth/login/two-factor", new { code, keepSignedIn = false, rememberDevice }, CancellationToken);

    private static Task<HttpResponseMessage> SendRecoveryCodeAsync(HttpClient client, string recoveryCode) =>
        client.PostAsJsonAsync("/api/auth/login/recovery-code", new { recoveryCode }, CancellationToken);
}
