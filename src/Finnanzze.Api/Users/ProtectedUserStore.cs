using Finnanzze.Api.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Finnanzze.Api.Users;

/// <summary>
/// Encrypts the 2FA secret and the recovery codes, which Identity keeps as plain text by default.
/// The encryption keys live outside the database, so a leaked backup does not reveal them.
/// </summary>
public sealed class ProtectedUserStore(FinnanzzeDbContext context, IDataProtectionProvider dataProtectionProvider)
    : UserOnlyStore<User, FinnanzzeDbContext, Guid>(context)
{
    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("Finnanzze.UserTokens");

    public override Task SetTokenAsync(
        User user, string loginProvider, string name, string? value, CancellationToken cancellationToken) =>
        base.SetTokenAsync(
            user, loginProvider, name, value is null ? null : _protector.Protect(value), cancellationToken);

    public override async Task<string?> GetTokenAsync(
        User user, string loginProvider, string name, CancellationToken cancellationToken) =>
        await base.GetTokenAsync(user, loginProvider, name, cancellationToken) is { } value
            ? _protector.Unprotect(value)
            : null;
}
