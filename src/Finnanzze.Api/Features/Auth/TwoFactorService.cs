using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace Finnanzze.Api.Features.Auth;

public sealed class TwoFactorService(UserManager<User> userManager, SignInManager<User> signInManager)
{
    private const string Issuer = "Finnanzze";
    private const int RecoveryCodeCount = 10;

    /// <summary>Authenticator apps show the code as "123 456".</summary>
    public static string Normalize(string code) => code.Replace(" ", string.Empty, StringComparison.Ordinal);

    /// <summary>Creates a new secret. The 2FA only starts to be required after <see cref="EnableAsync"/>.</summary>
    public async Task<Result<TwoFactorSetupResponse>> StartAsync(User user)
    {
        // A new secret while the 2FA is on would lock out the authenticator app in use
        if (user.TwoFactorEnabled)
        {
            return Result.Failure<TwoFactorSetupResponse>(AuthErrors.TwoFactorAlreadyEnabled);
        }

        await userManager.ResetAuthenticatorKeyAsync(user);
        await signInManager.RefreshSignInAsync(user);

        var key = (await userManager.GetAuthenticatorKeyAsync(user))!;
        var account = Uri.EscapeDataString($"{Issuer}:{user.Email}");
        return Result.Success(new TwoFactorSetupResponse(
            key, $"otpauth://totp/{account}?secret={key}&issuer={Issuer}&digits=6"));
    }

    /// <summary>Turns the 2FA on after a valid code, which proves that the app was configured.</summary>
    public async Task<Result<RecoveryCodesResponse>> EnableAsync(User user, EnableTwoFactorRequest request)
    {
        if (user.TwoFactorEnabled)
        {
            return Result.Failure<RecoveryCodesResponse>(AuthErrors.TwoFactorAlreadyEnabled);
        }

        var isValid = await userManager.VerifyTwoFactorTokenAsync(
            user, userManager.Options.Tokens.AuthenticatorTokenProvider, Normalize(request.Code));

        if (!isValid)
        {
            return Result.Failure<RecoveryCodesResponse>(AuthErrors.WrongTwoFactorCode);
        }

        await userManager.SetTwoFactorEnabledAsync(user, enabled: true);
        return await CreateRecoveryCodesAsync(user);
    }

    public async Task<DomainError?> DisableAsync(User user, ConfirmPasswordRequest request)
    {
        if (!user.TwoFactorEnabled)
        {
            return AuthErrors.TwoFactorNotEnabled;
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            return AuthErrors.WrongPassword;
        }

        await userManager.SetTwoFactorEnabledAsync(user, enabled: false);
        await userManager.ResetAuthenticatorKeyAsync(user);
        await signInManager.ForgetTwoFactorClientAsync();
        await signInManager.RefreshSignInAsync(user);
        return null;
    }

    /// <summary>Replaces the recovery codes: the old ones stop working.</summary>
    public async Task<Result<RecoveryCodesResponse>> ReplaceRecoveryCodesAsync(User user, ConfirmPasswordRequest request)
    {
        if (!user.TwoFactorEnabled)
        {
            return Result.Failure<RecoveryCodesResponse>(AuthErrors.TwoFactorNotEnabled);
        }

        return await userManager.CheckPasswordAsync(user, request.Password)
            ? await CreateRecoveryCodesAsync(user)
            : Result.Failure<RecoveryCodesResponse>(AuthErrors.WrongPassword);
    }

    private async Task<Result<RecoveryCodesResponse>> CreateRecoveryCodesAsync(User user)
    {
        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        await signInManager.RefreshSignInAsync(user);
        return Result.Success(new RecoveryCodesResponse([.. codes!]));
    }
}
