using System.Security.Claims;

namespace Finnanzze.Api.Users;

/// <summary>Reads the user from the session cookie, already verified by the authentication.</summary>
public sealed class HttpContextUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new InvalidOperationException("The current operation has no signed-in user.");
}
