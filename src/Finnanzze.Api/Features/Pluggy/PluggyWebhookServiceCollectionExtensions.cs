using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Finnanzze.Api.Features.Pluggy;

public static class PluggyWebhookServiceCollectionExtensions
{
    public const string RateLimit = "pluggy-webhook";

    public static IServiceCollection AddPluggyWebhooks(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<WebhookOptions>(configuration.GetSection("Pluggy"));
        services.AddSingleton<WebhookInbox>();
        services.AddHostedService<WebhookConsumer>();
        services.AddScoped<PluggySettingsService>();

        // A limit of its own: Pluggy sends a burst of notices from a single address after each refresh, more
        // than the limit of the sign-in allows, and a refused notice only comes back about 15 minutes later
        var perMinute = configuration.GetValue("RateLimiting:WebhookPerMinute", 60);
        services.Configure<RateLimiterOptions>(options => options.AddPolicy(RateLimit, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) })));

        return services;
    }
}
