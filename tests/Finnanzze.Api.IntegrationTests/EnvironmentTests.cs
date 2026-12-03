using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

public sealed class EnvironmentTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task OpenApi_InDevelopment_DescribesTheEndpoints()
    {
        var document = await Client.GetFromJsonAsync<JsonElement>("/openapi/v1.json", CancellationToken);

        document.GetProperty("paths").EnumerateObject().Select(path => path.Name).Should().Contain(
            ["/api/accounts", "/api/categories/{id}", "/api/transactions", "/api/transfers"]);
        document.GetProperty("components").GetProperty("schemas").GetProperty("TransactionResponse")
            .GetProperty("properties").GetProperty("amount").GetProperty("type").GetString().Should().Be("number");
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task Documentation_InProduction_DoesNotExist(string url)
    {
        await using var production = Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = production.CreateClient();

        using var response = await client.GetAsync(new Uri(url, UriKind.Relative), CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public void DevelopmentUser_InProduction_NeverIdentifiesAnyone()
    {
        var environment = Factory.Services.GetRequiredService<IHostEnvironment>();
        var configuration = Factory.Services.GetRequiredService<IConfiguration>();
        var original = environment.EnvironmentName;
        environment.EnvironmentName = "Production";

        var readId = () => new DevelopmentUser(configuration, environment).Id;

        readId.Should().Throw<InvalidOperationException>();
        environment.EnvironmentName = original;
        readId().Should().NotBeEmpty();
    }
}
