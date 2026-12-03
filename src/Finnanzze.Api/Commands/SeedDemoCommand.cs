using Finnanzze.Api.Data;
using Finnanzze.Api.Demo;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Identity;

namespace Finnanzze.Api.Commands;

/// <summary>Creates a demo account, with a random password, and fills it with invented data.</summary>
public static class SeedDemoCommand
{
    public const string Name = "seed-demo";
    public const string Email = "demo@finnanzze.example";

    /// <returns>The process exit code: 0 when the data was created, 1 when it was refused.</returns>
    public static async Task<int> RunAsync(IServiceProvider services, TextWriter output)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();

        if (await DemoSeeder.HasAnyDataAsync(db, CancellationToken.None))
        {
            await output.WriteLineAsync("Nothing changed: demo data is only created in an empty database.");
            return 1;
        }

        var user = new User { UserName = Email, Email = Email };
        var password = RandomPassword.Create();

        await using var transaction = await db.Database.BeginTransactionAsync();
        var created = await scope.ServiceProvider.GetRequiredService<UserManager<User>>().CreateAsync(user, password);

        if (!created.Succeeded)
        {
            await output.WriteLineAsync("Nothing changed: the demo account could not be created.");
            return 1;
        }

        var saoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var now = TimeZoneInfo.ConvertTime(scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow(), saoPaulo);
        await DemoSeeder.SeedAsync(db, user.Id, DateOnly.FromDateTime(now.DateTime), CancellationToken.None);
        await transaction.CommitAsync();

        await output.WriteLineAsync($"Demo data created. Sign in with {Email} and the password {password}");
        return 0;
    }
}
