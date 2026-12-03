using Finnanzze.Api.Data;
using Finnanzze.Api.Users;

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
            db,
            scope.ServiceProvider.GetRequiredService<ICurrentUser>().Id,
            DateOnly.FromDateTime(now.DateTime),
            CancellationToken.None);

        await Console.Out.WriteLineAsync(seeded
            ? "Demo data created."
            : "Nothing changed: demo data is only created in an empty database.");

        return seeded ? 0 : 1;
    }
}
