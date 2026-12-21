using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Api.IntegrationTests.Logging;
using Finnanzze.Api.IntegrationTests.Pluggy;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Respawn;
using Serilog.Core;
using Testcontainers.PostgreSql;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

/// <summary>Runs the API in memory against a real PostgreSQL, started in Docker just for the tests.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Email = "owner@finnanzze.example";
    public const string Password = "correct horse battery";
    public const string SetupCode = "TEST-SETUP-CODE";
    public const string WebhookSecret = "whsec_0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    /// <summary>Id of the user that most tests sign in with.</summary>
    public static readonly Guid UserId = Guid.CreateVersion7();

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18.7").Build();
    private Respawner? _respawner;

    /// <summary>When set, reading the current user throws it: the way to cause an unexpected error in any endpoint.</summary>
    public Exception? UserFailure { get; set; }

    public LogCapture Logs { get; } = new();

    public FakeEmailSender Emails { get; } = new();

    public FakePushSender Pushes { get; } = new();

    /// <summary>Answers in place of the Pluggy API (D-077).</summary>
    public FakePluggy Pluggy { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();

        // Starting the app is enough to create the tables: it applies the migrations, as in production (D-110)
        _ = Services;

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

    /// <summary>A client with its own cookies, like a separate browser.</summary>
    public HttpClient CreateBrowser() => CreateDefaultClient(new AntiforgeryHandler(), new CookieContainerHandler());

    /// <summary>Other devices notice that a session ended within a minute. Here they check on every request.</summary>
    public WebApplicationFactory<Program> WithImmediateSessionCheck() =>
        WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero)));

    public async Task CreateUserAsync(Guid id, string email)
    {
        await using var scope = Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<UserManager<User>>()
            .CreateAsync(new User { Id = id, UserName = email, Email = email }, Password);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(result.ToString());
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());
        builder.UseSetting("Setup:Code", SetupCode);
        builder.UseSetting("RateLimiting:AuthAttemptsPerMinute", "100000");
        builder.UseSetting("Jobs:Enabled", "false");
        builder.UseSetting("Pluggy:ClientId", "test-client");
        builder.UseSetting("Pluggy:ClientSecret", "test-secret");
        builder.UseSetting("Pluggy:WebhookSecret", WebhookSecret);
        builder.ConfigureTestServices(services =>
        {
            services.AddScoped<ICurrentUser>(provider =>
                new TestUser(this, provider.GetRequiredService<IHttpContextAccessor>()));
            services.AddSingleton<ILogEventSink>(Logs);
            services.RemoveAll<IEmailSender>();
            services.RemoveAll<IPushSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.AddSingleton<IPushSender>(Pushes);
            services.AddHttpClient<PluggyClient>().ConfigurePrimaryHttpMessageHandler(() => Pluggy);

            // The real cost of the hash would only make each test slower
            services.Configure<PasswordHasherOptions>(options => options.IterationCount = 1);
        });
    }

    private async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(_database.GetConnectionString());
        await connection.OpenAsync();
        return connection;
    }
}
