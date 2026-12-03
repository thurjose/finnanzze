using System.Net;
using System.Net.Http.Json;
using System.Text;
using AwesomeAssertions;
using Finnanzze.Api.Features.Accounts;
using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.IntegrationTests.Features;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Logging;

/// <summary>Uses marked values in the main flows and fails if any of them reaches the logs (D-090).</summary>
public sealed class LogPrivacyTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Marker = "PRIVATE-MARKER";
    private const decimal Amount = -98765.43m;

    [Fact]
    public async Task Logs_NeverContainFinancialData()
    {
        Factory.Logs.Clear();

        using var createAccount = await Client.PostAsJsonAsync(
            "/api/accounts", new { name = Marker, type = "checking", currencyCode = "BRL", openingBalance = Amount }, CancellationToken);
        var account = await createAccount.ReadAsync<AccountResponse>(HttpStatusCode.Created);
        await PostTransactionAsync(new { accountId = account.Id, categoryId = (Guid?)null, amount = Amount, date = "2026-12-02", description = Marker });
        await PostTransactionAsync(new { accountId = Guid.Empty, categoryId = (Guid?)null, amount = Amount, date = "2026-12-02", description = Marker });
        await PostTransactionAsync(new { accountId = account.Id, categoryId = (Guid?)null, amount = 0m, date = "2026-12-02", description = Marker });
        using var malformed = new StringContent($$"""{"amount":"{{Marker}}"}""", Encoding.UTF8, "application/json");
        using var malformedResponse = await Client.PostAsync("/api/transactions", malformed, CancellationToken);
        using var query = await Client.GetAsync($"/api/transactions?from={Marker}", CancellationToken);
        using var conflict = await Client.DeleteAsync($"/api/accounts/{account.Id}", CancellationToken);

        Factory.Logs.AllText.Should().Contain("/api/transactions", "the requests must have been logged")
            .And.NotContain(Marker)
            .And.NotContain("98765");
    }

    [Fact]
    public async Task Logs_NeverContainCredentials()
    {
        Factory.Logs.Clear();
        using var browser = Factory.CreateBrowser();

        await SignInAsync(browser, ApiFactory.Email);
        using var wrong = await browser.PostAsJsonAsync(
            "/api/auth/login", new { email = $"{Marker}@finnanzze.example", password = Marker, keepSignedIn = false }, CancellationToken);
        using var start = await browser.PostAsync("/api/auth/two-factor/start", null, CancellationToken);
        var key = (await start.ReadAsync<TwoFactorSetupResponse>(HttpStatusCode.OK)).SharedKey;
        using var forgot = await browser.PostAsJsonAsync("/api/auth/forgot-password", new { email = ApiFactory.Email }, CancellationToken);
        var resetLink = Factory.Emails.Sent.Single(email => email.Message.Url.StartsWith("/reset-password", StringComparison.Ordinal)).Message.Url;
        using var reset = await browser.PostAsJsonAsync(
            "/api/auth/reset-password", new { userId = UserId, token = Marker, newPassword = Marker + Marker }, CancellationToken);

        Factory.Logs.AllText.Should().Contain("/api/auth/login")
            .And.NotContain(ApiFactory.Email)
            .And.NotContain(ApiFactory.Password)
            .And.NotContain(Marker)
            .And.NotContain(key)
            .And.NotContain(resetLink.Split("token=")[1]);
    }

    [Fact]
    public async Task UnexpectedError_HidesTheDetails_ButLogsWhereItHappened()
    {
        Factory.Logs.Clear();
        Factory.UserFailure = new InvalidOperationException(Marker);

        using var response = await Client.GetAsync("/api/accounts", CancellationToken);
        Factory.UserFailure = null;

        await response.ShouldFailAsync(HttpStatusCode.InternalServerError, "server.unexpected");
        (await response.Content.ReadAsStringAsync(CancellationToken)).Should().NotContain(Marker);
        Factory.Logs.AllText.Should().Contain("System.InvalidOperationException")
            .And.Contain("AccountService")
            .And.NotContain(Marker);
    }

    private async Task PostTransactionAsync(object request)
    {
        using var response = await Client.PostAsJsonAsync("/api/transactions", request, CancellationToken);
    }
}
