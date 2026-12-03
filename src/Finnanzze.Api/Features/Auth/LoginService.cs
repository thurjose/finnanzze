using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace Finnanzze.Api.Features.Auth;

public sealed class LoginService(UserManager<User> userManager, SignInManager<User> signInManager)
{
    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request)
    {
        // An unknown email and a wrong password get the same answer
        if (await userManager.FindByEmailAsync(request.Email) is not { } user)
        {
            return Result.Failure<LoginResponse>(AuthErrors.InvalidCredentials);
        }

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, request.KeepSignedIn, lockoutOnFailure: true);

        return result switch
        {
            { RequiresTwoFactor: true } => Result.Success(new LoginResponse(LoginStatus.TwoFactorRequired)),
            _ => ToResult(result, AuthErrors.InvalidCredentials),
        };
    }

    public async Task<Result<LoginResponse>> LoginWithTwoFactorAsync(TwoFactorLoginRequest request) => ToResult(
        await signInManager.TwoFactorAuthenticatorSignInAsync(
            TwoFactorService.Normalize(request.Code), request.KeepSignedIn, request.RememberDevice),
        AuthErrors.InvalidCode);

    public async Task<Result<LoginResponse>> LoginWithRecoveryCodeAsync(RecoveryCodeLoginRequest request) => ToResult(
        await signInManager.TwoFactorRecoveryCodeSignInAsync(request.RecoveryCode.Trim()),
        AuthErrors.InvalidCode);

    public Task LogoutAsync() => signInManager.SignOutAsync();

    /// <summary>Changes the security stamp, which invalidates every session and every remembered device.</summary>
    public async Task LogoutEverywhereAsync(User user)
    {
        await userManager.UpdateSecurityStampAsync(user);
        await signInManager.ForgetTwoFactorClientAsync();
        await signInManager.SignOutAsync();
    }

    /// <summary>Changes the password and ends the sessions on the other devices.</summary>
    public async Task<DomainError?> ChangePasswordAsync(User user, ChangePasswordRequest request)
    {
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

        if (!result.Succeeded)
        {
            return AuthErrors.WrongPassword;
        }

        await signInManager.RefreshSignInAsync(user);
        return null;
    }

    private static Result<LoginResponse> ToResult(SignInResult result, DomainError error) => result switch
    {
        { Succeeded: true } => Result.Success(new LoginResponse(LoginStatus.SignedIn)),
        { IsLockedOut: true } => Result.Failure<LoginResponse>(AuthErrors.LockedOut),
        _ => Result.Failure<LoginResponse>(error),
    };
}
