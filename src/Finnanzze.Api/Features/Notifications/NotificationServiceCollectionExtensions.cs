using Finnanzze.Api.Features.Auth;

namespace Finnanzze.Api.Features.Notifications;

public static class NotificationServiceCollectionExtensions
{
    public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        services.Configure<WebPushOptions>(configuration.GetSection("WebPush"));
        services.Configure<JobOptions>(configuration.GetSection("Jobs"));

        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddHttpClient<IPushSender, WebPushSender>();

        services.AddScoped<Notifier>();
        services.AddScoped<NotificationService>();
        services.AddScoped<BillReminderService>();
        services.AddScoped<DeviceRecognizer>();
        services.AddHostedService<NotificationJob>();

        return services;
    }
}
