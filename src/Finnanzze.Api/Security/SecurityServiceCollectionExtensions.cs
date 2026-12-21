using System.Threading.RateLimiting;
using Finnanzze.Api.Common;
using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace Finnanzze.Api.Security;

public static class SecurityServiceCollectionExtensions
{
    public const string AuthRateLimit = "auth";
    public const int PasswordMinLength = 12;

    private static readonly TimeSpan SessionDuration = TimeSpan.FromDays(14);
    private static readonly TimeSpan RememberedDeviceDuration = TimeSpan.FromDays(30);

    public static IServiceCollection AddSecurity(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<JobUser>();
        services.AddScoped<ICurrentUser, HttpContextUser>();

        AddIdentity(services, environment);
        AddDataProtectionKeys(services, configuration, environment);
        AddRateLimiting(services, configuration);

        services.AddAntiforgery(options =>
        {
            options.HeaderName = AntiforgeryFilter.HeaderName;
            options.Cookie.Name = "finnanzze.antiforgery";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = SecurePolicy(environment);
        });

        return services;
    }

    /// <summary>Always HTTPS, except in development: Safari drops secure cookies on http://localhost.</summary>
    public static CookieSecurePolicy SecurePolicy(IHostEnvironment environment) =>
        environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

    private static void AddIdentity(IServiceCollection services, IHostEnvironment environment)
    {
        services.AddIdentityCore<User>(options =>
            {
                // Length protects more than mandatory symbols, which people replace in predictable ways
                options.Password.RequiredLength = PasswordMinLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.User.RequireUniqueEmail = true;
            })
            .AddUserStore<ProtectedUserStore>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        // The link of "forgot my password" expires soon, because it travels in an email
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));

        // How long a session lives after "sign out everywhere" or a password change on another device
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddAuthorization();

        Configure(IdentityConstants.ApplicationScheme, "finnanzze.session", SessionDuration);
        Configure(IdentityConstants.TwoFactorUserIdScheme, "finnanzze.2fa", TimeSpan.FromMinutes(5));
        Configure(IdentityConstants.TwoFactorRememberMeScheme, "finnanzze.device", RememberedDeviceDuration);

        void Configure(string scheme, string cookieName, TimeSpan duration) =>
            services.Configure<CookieAuthenticationOptions>(scheme, options =>
            {
                options.Cookie.Name = cookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = SecurePolicy(environment);
                options.ExpireTimeSpan = duration;
                options.SlidingExpiration = scheme == IdentityConstants.ApplicationScheme;

                // An API answers with a status code, and the front-end shows the sign-in page
                options.Events.OnRedirectToLogin = context =>
                    WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized, ProblemCodes.Unauthenticated);

                // The session cookie is issued after the password, the 2FA and the recovery code alike
                if (scheme == IdentityConstants.ApplicationScheme)
                {
                    options.Events.OnSignedIn = context => context.HttpContext.RequestServices
                        .GetRequiredService<DeviceRecognizer>().OnSignedInAsync(context.HttpContext, context.Principal!);
                }
            });
    }

    private static void AddDataProtectionKeys(
        IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var dataProtection = services.AddDataProtection().SetApplicationName("Finnanzze");

        if (configuration["DataProtection:KeysPath"] is { Length: > 0 } path)
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(path));
        }
        else if (!environment.IsDevelopment())
        {
            // Without a fixed folder, each new container would sign everyone out and lose the 2FA secret
            throw new InvalidOperationException("Set the DataProtection:KeysPath configuration to a persistent folder.");
        }
    }

    private static void AddRateLimiting(IServiceCollection services, IConfiguration configuration)
    {
        var attemptsPerMinute = configuration.GetValue("RateLimiting:AuthAttemptsPerMinute", 10);

        services.AddRateLimiter(options =>
        {
            options.AddPolicy(AuthRateLimit, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = attemptsPerMinute, Window = TimeSpan.FromMinutes(1) }));

            options.OnRejected = async (context, _) =>
                await WriteProblemAsync(context.HttpContext, StatusCodes.Status429TooManyRequests, ProblemCodes.TooMany);
        });
    }

    private static async Task WriteProblemAsync(HttpContext httpContext, int statusCode, string code)
    {
        httpContext.Response.StatusCode = statusCode;

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Status = statusCode, Extensions = { [ProblemCodes.Extension] = code } },
        });
    }
}
