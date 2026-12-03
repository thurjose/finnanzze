using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

public sealed class EnvironmentTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task OpenApi_InDevelopment_DescribesTheEndpoints()
    {
        var document = await Client.GetFromJsonAsync<JsonElement>("/openapi/v1.json", CancellationToken);

        document.GetProperty("paths").EnumerateObject().Select(path => path.Name).Should().Contain(
            ["/api/accounts", "/api/categories/{id}", "/api/transactions", "/api/transfers", "/api/auth/login"]);
        document.GetProperty("components").GetProperty("schemas").GetProperty("TransactionResponse")
            .GetProperty("properties").GetProperty("amount").GetProperty("type").GetString().Should().Be("number");
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task Documentation_InProduction_DoesNotExist(string url)
    {
        await using var production = CreateProduction();
        using var client = production.CreateClient();

        using var response = await client.GetAsync(new Uri(url, UriKind.Relative), CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cookies_InProduction_AreOnlySentOverHttps()
    {
        await using var production = CreateProduction();
        using var client = production.CreateClient(new() { BaseAddress = new("https://localhost"), HandleCookies = false });

        using var response = await client.GetAsync("/api/auth/session", CancellationToken);

        response.Headers.GetValues("Set-Cookie").Should().HaveCount(2)
            .And.OnlyContain(cookie => cookie.Contains("secure") && cookie.Contains("samesite=strict"));
    }

    [Fact]
    public async Task Start_InProductionWithoutAFolderForTheKeys_Fails()
    {
        await using var production = Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

        var start = () => production.Server;

        start.Should().Throw<InvalidOperationException>().WithMessage("*DataProtection:KeysPath*");
    }

    [Fact]
    public async Task Responses_CarryTheSecurityHeaders()
    {
        using var response = await Client.GetAsync("/api/accounts", CancellationToken);

        response.Headers.GetValues("Content-Security-Policy").Single().Should()
            .Contain("default-src 'self'").And.Contain("frame-ancestors 'none'").And.NotContain("unsafe");
        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
    }

    private WebApplicationFactory<Program> CreateProduction() => Factory.WithWebHostBuilder(builder => builder
        .UseEnvironment("Production")
        .UseSetting("DataProtection:KeysPath", Directory.CreateTempSubdirectory("finnanzze-keys").FullName));
}
