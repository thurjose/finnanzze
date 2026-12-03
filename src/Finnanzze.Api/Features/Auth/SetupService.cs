using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Auth;

/// <summary>Creates the only account of the instance. After that, the registration is closed for good.</summary>
public sealed class SetupService(
    FinnanzzeDbContext db, UserManager<User> userManager, SignInManager<User> signInManager, SetupCode setupCode)
{
    // Two simultaneous requests could both see an empty database, so they go one at a time
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<bool> IsNeededAsync(CancellationToken cancellationToken) =>
        !await db.Users.AnyAsync(cancellationToken);

    public async Task<DomainError?> CreateAccountAsync(SetupRequest request, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);

        try
        {
            if (!await IsNeededAsync(cancellationToken))
            {
                return AuthErrors.SetupClosed;
            }

            if (!setupCode.Matches(request.SetupCode))
            {
                return AuthErrors.InvalidSetupCode;
            }

            var user = new User { UserName = request.Email, Email = request.Email };

            // Account and categories are saved together, or neither is
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            if (!(await userManager.CreateAsync(user, request.Password)).Succeeded)
            {
                return AuthErrors.InvalidEmail;
            }

            db.AddRange(DefaultCategories.CreateFor(user.Id, request.Language));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await signInManager.SignInAsync(user, isPersistent: false);
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }
}
