using Finnanzze.Api.Common;
using Finnanzze.Api.Security;
using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Finnanzze.Api.Features.Auth;

[Route("api/auth")]
public sealed class AuthController(
    SetupService setupService,
    LoginService loginService,
    PasswordResetService passwordReset,
    UserManager<User> userManager,
    SetupCode setupCode,
    IAntiforgery antiforgery,
    IHostEnvironment environment) : ApiController
{
    /// <summary>Describes the session and renews the antiforgery token, so call it again after signing in or out.</summary>
    [HttpGet("session")]
    [AllowAnonymous]
    public async Task<SessionResponse> GetSession(CancellationToken cancellationToken)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append(AntiforgeryFilter.CookieName, tokens.RequestToken!, new CookieOptions
        {
            // The front-end has to read this one. It is useless without the other antiforgery cookie.
            HttpOnly = false,
            SameSite = SameSiteMode.Strict,
            Secure = SecurityServiceCollectionExtensions.SecurePolicy(environment) == CookieSecurePolicy.Always,
        });

        var user = await userManager.GetUserAsync(User);

        if (user is not null)
        {
            return new SessionResponse(
                NeedsSetup: false, IsSignedIn: true, user.Email, user.TwoFactorEnabled, passwordReset.IsAvailable);
        }

        var needsSetup = await setupService.IsNeededAsync(cancellationToken);

        if (needsSetup)
        {
            setupCode.Announce();
        }

        return new SessionResponse(
            needsSetup, IsSignedIn: false, Email: null, TwoFactorEnabled: false, passwordReset.IsAvailable);
    }

    [HttpPost("setup")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Setup(SetupRequest request, CancellationToken cancellationToken) =>
        await setupService.CreateAccountAsync(request, cancellationToken) is { } error ? Problem(error) : NoContent();

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request) =>
        ToActionResult(await loginService.LoginAsync(request));

    [HttpPost("login/two-factor")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
    public async Task<ActionResult<LoginResponse>> LoginWithTwoFactor(TwoFactorLoginRequest request) =>
        ToActionResult(await loginService.LoginWithTwoFactorAsync(request));

    [HttpPost("login/recovery-code")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
    public async Task<ActionResult<LoginResponse>> LoginWithRecoveryCode(RecoveryCodeLoginRequest request) =>
        ToActionResult(await loginService.LoginWithRecoveryCodeAsync(request));

    /// <summary>Always 204, so the answer does not tell whether the email belongs to the account.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await passwordReset.RequestAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request) =>
        await passwordReset.ResetAsync(request) is { } error ? Problem(error) : NoContent();

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await loginService.LogoutAsync();
        return NoContent();
    }

    [HttpPost("logout-everywhere")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutEverywhere()
    {
        if (await userManager.GetUserAsync(User) is not { } user)
        {
            return Unauthorized();
        }

        await loginService.LogoutEverywhereAsync(user);
        return NoContent();
    }

    [HttpPut("password")]
    [EnableRateLimiting(SecurityServiceCollectionExtensions.AuthRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (await userManager.GetUserAsync(User) is not { } user)
        {
            return Unauthorized();
        }

        return await loginService.ChangePasswordAsync(user, request) is { } error ? Problem(error) : NoContent();
    }

    private ActionResult<LoginResponse> ToActionResult(Domain.Common.Result<LoginResponse> result) =>
        result.IsSuccess ? result.Value : Problem(result.Error);
}
