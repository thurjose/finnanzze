using Finnanzze.Api.Common;
using Finnanzze.Api.Security;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Finnanzze.Api.Features.Auth;

/// <summary>Turns the 2FA of the signed-in user on and off.</summary>
[Route("api/auth/two-factor")]
[EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
public sealed class TwoFactorController(TwoFactorService service, UserManager<User> userManager) : ApiController
{
    [HttpPost("start")]
    public async Task<ActionResult<TwoFactorSetupResponse>> Start()
    {
        if (await userManager.GetUserAsync(User) is not { } user)
        {
            return Unauthorized();
        }

        var result = await service.StartAsync(user);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    [HttpPost("enable")]
    public async Task<ActionResult<RecoveryCodesResponse>> Enable(EnableTwoFactorRequest request)
    {
        if (await userManager.GetUserAsync(User) is not { } user)
        {
            return Unauthorized();
        }

        var result = await service.EnableAsync(user, request);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    [HttpPost("disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Disable(ConfirmPasswordRequest request)
    {
        if (await userManager.GetUserAsync(User) is not { } user)
        {
            return Unauthorized();
        }

        return await service.DisableAsync(user, request) is { } error ? Problem(error) : NoContent();
    }

    [HttpPost("recovery-codes")]
    public async Task<ActionResult<RecoveryCodesResponse>> ReplaceRecoveryCodes(ConfirmPasswordRequest request)
    {
        if (await userManager.GetUserAsync(User) is not { } user)
        {
            return Unauthorized();
        }

        var result = await service.ReplaceRecoveryCodesAsync(user, request);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }
}
