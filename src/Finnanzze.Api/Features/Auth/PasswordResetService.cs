using System.Text;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Finnanzze.Api.Features.Auth;

/// <summary>
/// "Forgot my password" by email (D-055). Only changes the password: the 2FA stays on, so whoever reads the
/// email of the owner still does not get in without the authenticator app or a recovery code.
/// </summary>
public sealed partial class PasswordResetService(
    UserManager<User> userManager, IEmailSender email, Notifier notifier, ILogger<PasswordResetService> logger)
{
    public bool IsAvailable => email.IsAvailable;

    /// <summary>Sends the link when the email belongs to the account. The answer is the same either way.</summary>
    public async Task RequestAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        if (!email.IsAvailable || await userManager.FindByEmailAsync(request.Email) is not { Email: { } address } user)
        {
            return;
        }

        // The token is signed with the security stamp, which changes with the new password: it works only once
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var url = $"/reset-password?user={user.Id}&token={WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token))}";
        var message = NotificationTexts.PasswordReset(await notifier.LanguageAsync(user.Id, cancellationToken), url);

        try
        {
            await email.SendAsync(address, message, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Telling the visitor that the email failed would tell them that the address exists
            LogEmailFailed(logger, exception.GetType().Name);
        }
    }

    public async Task<DomainError?> ResetAsync(ResetPasswordRequest request)
    {
        if (await userManager.FindByIdAsync(request.UserId.ToString()) is not { } user
            || Decode(request.Token) is not { } token)
        {
            return AuthErrors.InvalidResetLink;
        }

        // Also changes the security stamp, which ends the sessions on every device
        var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword);

        if (!result.Succeeded)
        {
            return result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? AuthErrors.InvalidResetLink
                : AuthErrors.InvalidPassword;
        }

        // Whoever proved to own the email may try again right away
        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        return null;
    }

    private static string? Decode(string token)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The password reset email failed with {ErrorType}")]
    private static partial void LogEmailFailed(ILogger logger, string errorType);
}
