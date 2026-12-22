using System.Security.Claims;

namespace Finnanzze.Api.Users;

/// <summary>
/// Reads the user from the session cookie, already verified by the authentication. A background job has no
/// request, so it sets the owner it works for in <see cref="JobUser"/> instead.
/// </summary>
public sealed class HttpContextUser(IHttpContextAccessor httpContextAccessor, JobUser jobUser) : ICurrentUser
{
    public Guid Id => jobUser.Id
        ?? (Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new InvalidOperationException("The current operation has no signed-in user."));
}
