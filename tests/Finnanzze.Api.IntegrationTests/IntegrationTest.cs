using System.Net.Http.Json;
using Finnanzze.Api.Data;
using Finnanzze.Api.Features.Rules;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollectionDefinition : ICollectionFixture<ApiFactory>
{
    public const string Name = "API";
}

/// <summary>Base of the tests that need the API: they share one database and start with only one user in it.</summary>
[Collection(ApiCollectionDefinition.Name)]
public abstract class IntegrationTest(ApiFactory factory) : IAsyncLifetime
{
    protected ApiFactory Factory { get; } = factory;

    /// <summary>Signed in as the default user, unless the test class starts without one.</summary>
    protected HttpClient Client { get; } = factory.CreateBrowser();

    protected static Guid UserId => ApiFactory.UserId;

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>Test classes about an instance that has no account yet change this to false.</summary>
    protected virtual bool StartsWithUser => true;

    public async ValueTask InitializeAsync()
    {
        await Factory.ResetDatabaseAsync();
        Factory.Emails.Reset();
        Factory.Pushes.Reset();
        Factory.Pluggy.Reset();

        // Pluggy's category tree is kept for a day in a singleton, so a test never sees the one of another
        Factory.Services.GetRequiredService<PluggyCategoryCatalogue>().Forget();

        if (StartsWithUser)
        {
            await Factory.CreateUserAsync(UserId, ApiFactory.Email);
            await SignInAsync(Client, ApiFactory.Email);
        }
    }

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <summary>A separate browser for an instance configured differently from the default one.</summary>
    protected static HttpClient CreateBrowser(WebApplicationFactory<Program> instance) =>
        instance.CreateDefaultClient(new AntiforgeryHandler(), new CookieContainerHandler());

    protected static async Task SignInAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email, password = ApiFactory.Password, keepSignedIn = false }, CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    protected async Task<Guid> CreateOtherUserAsync(string email = "other@finnanzze.example")
    {
        var id = Guid.CreateVersion7();
        await Factory.CreateUserAsync(id, email);
        return id;
    }

    /// <summary>Runs the action with a new context, as each request does, so nothing comes from memory.</summary>
    protected async Task<T> WithDbAsync<T>(Func<FinnanzzeDbContext, Task<T>> action)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>());
    }

    /// <summary>Runs a scoped service the way a job does: outside any request.</summary>
    protected async Task RunAsync<TService>(Func<TService, Task> action)
        where TService : notnull
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    protected Task SaveAsync(params object[] entities) => WithDbAsync(db =>
    {
        db.AddRange(entities);
        return db.SaveChangesAsync(CancellationToken);
    });
}
