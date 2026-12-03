namespace Finnanzze.Api.Features.Auth;

/// <summary>What the front-end needs to choose the first page. The email only appears when signed in.</summary>
/// <param name="NeedsSetup">True until the account is created.</param>
/// <param name="IsSignedIn">True when the request carries a valid session.</param>
/// <param name="Email">The email of the account, only when signed in.</param>
/// <param name="TwoFactorEnabled">Whether the account asks for the authenticator code.</param>
/// <param name="CanResetByEmail">Whether the server can send email, and so offer "forgot my password" (D-055).</param>
public sealed record SessionResponse(
    bool NeedsSetup, bool IsSignedIn, string? Email, bool TwoFactorEnabled, bool CanResetByEmail);

/// <summary>The language names the default categories: pt-BR, or anything else for English.</summary>
public sealed record SetupRequest(string SetupCode, string Email, string Password, string Language);

public sealed record LoginRequest(string Email, string Password, bool KeepSignedIn);

public enum LoginStatus
{
    SignedIn = 1,
    TwoFactorRequired = 2,
}

public sealed record LoginResponse(LoginStatus Status);

public sealed record TwoFactorLoginRequest(string Code, bool KeepSignedIn, bool RememberDevice);

public sealed record RecoveryCodeLoginRequest(string RecoveryCode);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

/// <summary>The URI goes in the QR code, and the key is for typing it by hand.</summary>
public sealed record TwoFactorSetupResponse(string SharedKey, string AuthenticatorUri);

public sealed record EnableTwoFactorRequest(string Code);

public sealed record ConfirmPasswordRequest(string Password);

/// <summary>Shown only once: the user stores them to enter without the authenticator app.</summary>
public sealed record RecoveryCodesResponse(IReadOnlyList<string> RecoveryCodes);

public sealed record ForgotPasswordRequest(string Email);

/// <summary>The user id and the token come from the link in the email.</summary>
public sealed record ResetPasswordRequest(Guid UserId, string Token, string NewPassword);
