using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Commands;

/// <summary>Last resort to recover the account: only who controls the server can run it.</summary>
public static class ResetAccessCommand
{
    public const string Name = "reset-access";

    /// <returns>The process exit code: 0 when the access was reset, 1 when there is no account.</returns>
    public static async Task<int> RunAsync(IServiceProvider services, TextWriter output)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        if (await db.Users.SingleOrDefaultAsync() is not { } user)
        {
            await output.WriteLineAsync("Nothing changed: this instance has no account.");
            return 1;
        }

        // Deleting the tokens also works when the encryption keys were lost and they can no longer be read
        await db.UserTokens.Where(token => token.UserId == user.Id).ExecuteDeleteAsync();

        var password = RandomPassword.Create();
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
        user.TwoFactorEnabled = false;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        // Saves everything above and ends the sessions on every device
        await userManager.UpdateSecurityStampAsync(user);

        await output.WriteLineAsync(
            $"Access reset for {user.Email}. The 2FA is off and the new password is {password}. Change it after signing in.");
        return 0;
    }
}
