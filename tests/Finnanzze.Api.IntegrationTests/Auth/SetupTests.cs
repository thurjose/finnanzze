using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.Features.Categories;
using Finnanzze.Api.IntegrationTests.Features;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Auth;

public sealed class SetupTests(ApiFactory factory) : IntegrationTest(factory)
{
    protected override bool StartsWithUser => false;

    [Fact]
    public async Task Setup_CreatesTheAccountWithCategories_SignsIn_AndClosesTheRegistration()
    {
        (await GetSessionAsync(Client)).NeedsSetup.Should().BeTrue();

        using var setup = await SetupAsync(Client);

        setup.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetSessionAsync(Client)).Should().Be(new SessionResponse(false, true, ApiFactory.Email, false, true));
        (await Client.GetFromJsonAsync<CategoryResponse[]>("/api/categories", ApiAssertions.Json, CancellationToken))
            .Should().HaveCount(15).And.Contain(category => category.Name == "Alimentação");

        using var stranger = Factory.CreateBrowser();
        (await GetSessionAsync(stranger)).Should().Be(new SessionResponse(false, false, null, false, true));
        using var second = await SetupAsync(stranger, email: "stranger@finnanzze.example");
        await second.ShouldFailAsync(HttpStatusCode.Conflict, "auth.setup_closed");
    }

    [Fact]
    public async Task Setup_WithSimultaneousRequests_CreatesOnlyOneAccount()
    {
        var browsers = Enumerable.Range(1, 5).Select(_ => Factory.CreateBrowser()).ToArray();

        var responses = await Task.WhenAll(
            browsers.Select((browser, index) => SetupAsync(browser, email: $"user{index}@finnanzze.example")));

        responses.Count(response => response.StatusCode == HttpStatusCode.NoContent).Should().Be(1);
        (await WithDbAsync(db => db.Users.CountAsync(CancellationToken))).Should().Be(1);
        Array.ForEach(responses, response => response.Dispose());
        Array.ForEach(browsers, browser => browser.Dispose());
    }

    [Fact]
    public async Task Setup_WithTheWrongCode_CreatesNothing()
    {
        using var response = await SetupAsync(Client, code: "WRONG");

        await response.ShouldFailAsync(HttpStatusCode.Unauthorized, "auth.invalid_setup_code");
        (await WithDbAsync(db => db.Users.CountAsync(CancellationToken))).Should().Be(0);
    }

    [Theory]
    [InlineData("not-an-email", ApiFactory.Password, "email", "auth.invalid_email")]
    [InlineData(ApiFactory.Email, "short", "password", "auth.invalid_password")]
    public async Task Setup_WithInvalidField_SaysWhichOne(string email, string password, string field, string code)
    {
        using var response = await SetupAsync(Client, email: email, password: password);

        await response.ShouldRejectFieldAsync(field, code);
    }

    [Fact]
    public async Task SetupCode_WhenGenerated_IsLoggedOnceOnTheFirstVisit_AndWorks()
    {
        await using var instance = Factory.WithWebHostBuilder(builder => builder.UseSetting("Setup:Code", string.Empty));
        using var client = CreateBrowser(instance);
        Factory.Logs.Clear();

        await GetSessionAsync(client);
        await GetSessionAsync(client);

        const string prefix = "Use this setup code to create it: \"";
        var log = Factory.Logs.AllText;
        log.Split(prefix).Should().HaveCount(2, "the code appears once");
        using var response = await SetupAsync(client, code: log.Split(prefix)[1].Split('"')[0]);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private static Task<HttpResponseMessage> SetupAsync(
        HttpClient client, string code = ApiFactory.SetupCode, string email = ApiFactory.Email, string password = ApiFactory.Password) =>
        client.PostAsJsonAsync("/api/auth/setup", new { setupCode = code, email, password, language = "pt-BR" }, CancellationToken);

    private static async Task<SessionResponse> GetSessionAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<SessionResponse>("/api/auth/session", CancellationToken))!;
}
