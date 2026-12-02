using Microsoft.AspNetCore.Identity;

namespace Finnanzze.Api.Users;

/// <summary>Owner of the instance. Identity stores the password hash, the lockout and the 2FA state.</summary>
public sealed class User : IdentityUser<Guid>
{
    public User()
    {
        Id = Guid.CreateVersion7();
    }
}
