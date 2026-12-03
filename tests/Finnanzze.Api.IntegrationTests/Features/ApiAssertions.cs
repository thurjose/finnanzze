using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;

namespace Finnanzze.Api.IntegrationTests.Features;

internal static class ApiAssertions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response, HttpStatusCode expected)
    {
        response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public static async Task ShouldFailAsync(this HttpResponseMessage response, HttpStatusCode expected, string code)
    {
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var problem = await response.ReadAsync<JsonElement>(expected);
        problem.GetProperty("code").GetString().Should().Be(code);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    public static async Task ShouldRejectFieldAsync(this HttpResponseMessage response, string field, string code)
    {
        var problem = await response.ReadAsync<JsonElement>(HttpStatusCode.BadRequest);
        problem.GetProperty("code").GetString().Should().Be("request.validation_failed");
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        problem.GetProperty("errors").GetProperty(field)[0].GetString().Should().Be(code);
    }
}
