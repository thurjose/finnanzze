using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

/// <summary>
/// Keeps web/openapi.json, from which the front-end types are generated, equal to the API.
/// "make types" runs this test with UPDATE_OPENAPI set, to rewrite the file.
/// </summary>
public sealed class OpenApiFileTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    [Fact]
    public async Task File_MatchesTheApi()
    {
        var document = JsonNode.Parse(await Client.GetStringAsync("/openapi/v1.json", CancellationToken))!.AsObject();
        document.Remove("servers");
        var expected = document.ToJsonString(Indented).ReplaceLineEndings("\n") + "\n";
        var path = Path.Combine(FindRepositoryRoot(), "web", "openapi.json");

        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") is not null)
        {
            await File.WriteAllTextAsync(path, expected, CancellationToken);
        }

        var actual = File.Exists(path) ? await File.ReadAllTextAsync(path, CancellationToken) : string.Empty;
        (actual == expected).Should().BeTrue("the API changed, so run \"make types\" and commit the result");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (!File.Exists(Path.Combine(directory.FullName, "Finnanzze.slnx")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("Repository root not found.");
        }

        return directory.FullName;
    }
}
