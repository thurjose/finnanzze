using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Commands;
using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.IntegrationTests.Features;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Commands;

public sealed class ResetAccessCommandTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Run_WorksEvenWithUnreadableTwoFactorData_AndALockedAccount()
    {
        // The state after losing the encryption keys: 2FA on, and a secret that nobody can decrypt
        await WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(CancellationToken);
            user.TwoFactorEnabled = true;
            user.LockoutEnd = DateTimeOffset.UtcNow.AddHours(1);
            db.UserTokens.Add(new() { UserId = user.Id, LoginProvider = "[AspNetUserStore]", Name = "AuthenticatorKey", Value = "unreadable" });
            return await db.SaveChangesAsync(CancellationToken);
        });
        using var output = new StringWriter(CultureInfo.InvariantCulture);

        (await ResetAccessCommand.RunAsync(Factory.Services, output)).Should().Be(0);

        var password = output.ToString().Split("password is ")[1].Split('.')[0];
        using var browser = Factory.CreateBrowser();
        using var login = await browser.PostAsJsonAsync(
            "/api/auth/login", new { email = ApiFactory.Email, password, keepSignedIn = false }, CancellationToken);
        (await login.ReadAsync<LoginResponse>(HttpStatusCode.OK)).Status.Should().Be(LoginStatus.SignedIn);
    }

    [Fact]
    public async Task Run_WithoutAnAccount_ChangesNothing()
    {
        await Factory.ResetDatabaseAsync();
        using var output = new StringWriter(CultureInfo.InvariantCulture);

        (await ResetAccessCommand.RunAsync(Factory.Services, output)).Should().Be(1);
    }
}
