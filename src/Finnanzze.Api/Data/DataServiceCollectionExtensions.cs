using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Data;

public static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Set the ConnectionStrings:Database configuration.");

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<SaveEntityInterceptor>();
        services.AddDbContext<FinnanzzeDbContext>((provider, options) => options
            .UseNpgsql(connectionString)
            .AddInterceptors(provider.GetRequiredService<SaveEntityInterceptor>()));

        return services;
    }
}
