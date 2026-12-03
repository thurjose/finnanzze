using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

public sealed class FrontEndTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/settings")]
    public async Task Pages_OpenTheApp_AndAreNeverKeptOld(string url)
    {
        await using var instance = WithFrontEnd();
        using var browser = CreateBrowser(instance);

        using var response = await browser.GetAsync(new Uri(url, UriKind.Relative), CancellationToken);

        (await response.Content.ReadAsStringAsync(CancellationToken)).Should().Be("the app");
        response.Headers.CacheControl!.NoCache.Should().BeTrue();
        response.Headers.Contains("Content-Security-Policy").Should().BeTrue();
    }

    [Fact]
    public async Task Assets_AreKeptByTheBrowser()
    {
        await using var instance = WithFrontEnd();
        using var browser = CreateBrowser(instance);

        using var response = await browser.GetAsync("/assets/app-hash.js", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.MaxAge.Should().Be(TimeSpan.FromDays(365));
    }

    [Theory]
    [InlineData("/api/unknown")]
    [InlineData("/assets/missing.js")]
    public async Task UnknownAddress_OfTheApiOrOfAFile_IsNotThePage(string url)
    {
        await using var instance = WithFrontEnd();
        using var browser = CreateBrowser(instance);

        using var response = await browser.GetAsync(new Uri(url, UriKind.Relative), CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private WebApplicationFactory<Program> WithFrontEnd()
    {
        var root = Directory.CreateTempSubdirectory("finnanzze-web").FullName;
        Directory.CreateDirectory(Path.Combine(root, "assets"));
        File.WriteAllText(Path.Combine(root, "index.html"), "the app");
        File.WriteAllText(Path.Combine(root, "assets", "app-hash.js"), "code");

        return Factory.WithWebHostBuilder(builder => builder.UseWebRoot(root));
    }
}
