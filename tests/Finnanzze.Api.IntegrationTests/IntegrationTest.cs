using Finnanzze.Api.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Finnanzze.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollectionDefinition : ICollectionFixture<ApiFactory>
{
    public const string Name = "API";
}

/// <summary>Base of the tests that need the API: they share one database and start with it empty.</summary>
[Collection(ApiCollectionDefinition.Name)]
public abstract class IntegrationTest(ApiFactory factory) : IAsyncLifetime
{
    protected ApiFactory Factory { get; } = factory;

    protected HttpClient Client { get; } = factory.CreateClient();

    protected Guid UserId => Factory.User.Id;

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await Factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <summary>Runs the action with a new context, as each request does, so nothing comes from memory.</summary>
    protected async Task<T> WithDbAsync<T>(Func<FinnanzzeDbContext, Task<T>> action)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>());
    }

    protected Task SaveAsync(params object[] entities) => WithDbAsync(db =>
    {
        db.AddRange(entities);
        return db.SaveChangesAsync(CancellationToken);
    });
}
