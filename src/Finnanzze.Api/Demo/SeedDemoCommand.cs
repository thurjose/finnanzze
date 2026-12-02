using System.Globalization;
using Finnanzze.Api.Data;

namespace Finnanzze.Api.Demo;

public static class SeedDemoCommand
{
    public const string Name = "seed-demo";

    /// <returns>The process exit code: 0 when the data was created, 1 when it was refused.</returns>
    public static async Task<int> RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();
        var saoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var now = TimeZoneInfo.ConvertTime(scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow(), saoPaulo);

        var seeded = await DemoSeeder.SeedAsync(
            db, DateOnly.FromDateTime(now.DateTime), CultureInfo.CurrentUICulture.Name, CancellationToken.None);

        await Console.Out.WriteLineAsync(seeded
            ? "Demo data created."
            : "Nothing changed: demo data is only created in an empty database.");

        return seeded ? 0 : 1;
    }
}
