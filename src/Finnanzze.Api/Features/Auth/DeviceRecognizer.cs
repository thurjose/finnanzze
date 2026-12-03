using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Finnanzze.Api.Data;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.Security;
using Finnanzze.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Auth;

/// <summary>
/// Tells whether a sign-in comes from a device that signed in before, and warns about the new ones (D-071).
/// Runs right after the session cookie is issued, so it covers the password, the 2FA and the recovery code.
/// </summary>
public sealed class DeviceRecognizer(
    FinnanzzeDbContext db, Notifier notifier, TimeProvider timeProvider, IHostEnvironment environment)
{
    public const string CookieName = "finnanzze.known";

    // Browsers keep a cookie for 400 days at most
    private static readonly TimeSpan CookieDuration = TimeSpan.FromDays(400);

    public async Task OnSignedInAsync(HttpContext httpContext, ClaimsPrincipal principal)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return;
        }

        var cancellationToken = httpContext.RequestAborted;
        var now = timeProvider.GetUtcNow();
        var devices = db.KnownDevices.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter])
            .Where(device => device.UserId == userId);

        if (httpContext.Request.Cookies[CookieName] is { } token
            && await devices.SingleOrDefaultAsync(device => device.TokenHash == Hash(token), cancellationToken) is { } known)
        {
            known.SignedIn(now);
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        // The device that creates the account is the first one, and warning about it would only be noise
        var isFirst = !await devices.AnyAsync(cancellationToken);
        var description = DeviceDescription.From(httpContext.Request.Headers.UserAgent);
        var newToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        db.Add(new KnownDevice(userId, Hash(newToken), description, now));
        await db.SaveChangesAsync(cancellationToken);

        httpContext.Response.Cookies.Append(CookieName, newToken, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = SecurityServiceCollectionExtensions.SecurePolicy(environment) == CookieSecurePolicy.Always,
            MaxAge = CookieDuration,
            IsEssential = true,
        });

        if (!isFirst)
        {
            await notifier.NotifyAsync(Notification.ForNewDevice(userId, description), cancellationToken);
        }
    }

    // Only the hash goes to the database, so a leaked backup does not let anyone pass as a known device
    private static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
