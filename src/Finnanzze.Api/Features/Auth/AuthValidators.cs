using Finnanzze.Api.Security;
using FluentValidation;

namespace Finnanzze.Api.Features.Auth;

public sealed class SetupValidator : AbstractValidator<SetupRequest>
{
    private const int EmailMaxLength = 254;

    public SetupValidator()
    {
        RuleFor(request => request.Email).Cascade(CascadeMode.Stop)
            .MaximumLength(EmailMaxLength).WithErrorCode(AuthErrors.InvalidEmail.Code)
            .EmailAddress().WithErrorCode(AuthErrors.InvalidEmail.Code);
        RuleFor(request => request.Password).NewPassword();
    }
}

public sealed class ChangePasswordValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordValidator()
    {
        RuleFor(request => request.NewPassword).NewPassword();
    }
}

public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordValidator()
    {
        RuleFor(request => request.NewPassword).NewPassword();
    }
}

internal static class AuthRules
{
    // The upper limit keeps a huge text from occupying the server with hashing
    private const int PasswordMaxLength = 128;

    public static void NewPassword<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Length(SecurityServiceCollectionExtensions.PasswordMinLength, PasswordMaxLength)
            .WithErrorCode(AuthErrors.InvalidPassword.Code);
}
