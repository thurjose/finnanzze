namespace Finnanzze.Api.Commands;

/// <summary>
/// The health check of the Docker image (D-110). The image has no shell nor curl, so the app itself asks its
/// /health endpoint. It runs before the app is built, so each check starts fast and uses little memory.
/// </summary>
public static class HealthCheckCommand
{
    public const string Name = "healthcheck";

    /// <returns>0 when the app and the database answer, 1 otherwise, as Docker expects.</returns>
    public static async Task<int> RunAsync()
    {
        // The images of .NET listen on 8080 unless this variable says otherwise
        var port = Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS")?.Split(';')[0] ?? "8080";
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

        try
        {
            using var response = await client.GetAsync(new Uri($"http://localhost:{port}/health"));
            return response.IsSuccessStatusCode ? 0 : 1;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return 1;
        }
    }
}
