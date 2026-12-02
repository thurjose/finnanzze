using System.Net;
using AwesomeAssertions;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

public sealed class HealthEndpointTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task GetHealth_WhenApiAndDatabaseAreRunning_ReturnsHealthy()
    {
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(CancellationToken)).Should().Be("Healthy");
    }
}
