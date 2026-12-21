namespace Finnanzze.Api.Features.Pluggy;

public static class PluggyServiceCollectionExtensions
{
    public static IServiceCollection AddPluggy(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PluggyOptions>(configuration.GetSection("Pluggy"));
        services.AddSingleton<PluggyApiKeyStore>();
        services.AddTransient<PluggyRetryHandler>();

        services.AddHttpClient<PluggyClient>((provider, http) =>
            {
                http.BaseAddress = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<PluggyOptions>>().Value.BaseUrl;
                http.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<PluggyRetryHandler>()

            // The default logs of HttpClient write the whole address, with the item and account ids (D-090)
            .RemoveAllLoggers();

        services.AddScoped<BankImporter>();
        services.AddScoped<BankConnectionService>();
        services.AddHostedService<SyncJob>();

        return services;
    }
}
