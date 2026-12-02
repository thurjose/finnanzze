using Finnanzze.Api.Data;
using Finnanzze.Api.IntegrationTests.Logging;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Respawn;
using Serilog.Core;
using Testcontainers.PostgreSql;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

/// <summary>Runs the API in memory against a real PostgreSQL, started in Docker just for the tests.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18.7").Build();
    private Respawner? _respawner;

    /// <summary>Who the API believes is signed in. Tests change it to act as someone else.</summary>
    public TestUser User { get; } = new();

    public LogCapture Logs { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>().Database.MigrateAsync();

        await using var connection = await OpenConnectionAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = ["__EFMigrationsHistory"],
        });
    }

    /// <summary>Deletes every row, so one test never sees the data of another.</summary>
    public async Task ResetDatabaseAsync()
    {
        await using var connection = await OpenConnectionAsync();
        await _respawner!.ResetAsync(connection);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ICurrentUser>(User);
            services.AddSingleton<ILogEventSink>(Logs);
        });
    }

    private async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(_database.GetConnectionString());
        await connection.OpenAsync();
        return connection;
    }
}
