using Finnanzze.Domain.Common;

namespace Finnanzze.Api.Features.Auth;

public static class AuthErrors
{
    public static readonly DomainError SetupClosed = new("auth.setup_closed", DomainErrorKind.Conflict);
    public static readonly DomainError InvalidSetupCode = new("auth.invalid_setup_code", DomainErrorKind.Unauthorized);
    public static readonly DomainError InvalidCredentials = new("auth.invalid_credentials", DomainErrorKind.Unauthorized);
    public static readonly DomainError LockedOut = new("auth.locked_out", DomainErrorKind.Unauthorized);
    public static readonly DomainError InvalidCode = new("auth.invalid_code", DomainErrorKind.Unauthorized);
    public static readonly DomainError InvalidEmail = new("auth.invalid_email");
    public static readonly DomainError InvalidPassword = new("auth.invalid_password");
    public static readonly DomainError WrongPassword = new("auth.wrong_password");
    public static readonly DomainError WrongTwoFactorCode = new("auth.wrong_two_factor_code");
    public static readonly DomainError TwoFactorAlreadyEnabled = new("auth.two_factor_already_enabled", DomainErrorKind.Conflict);
    public static readonly DomainError InvalidResetLink = new("auth.invalid_reset_link");
    public static readonly DomainError TwoFactorNotEnabled = new("auth.two_factor_not_enabled", DomainErrorKind.Conflict);
}
