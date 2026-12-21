using Finnanzze.Api.Users;
using Microsoft.AspNetCore.Http;

namespace Finnanzze.Api.IntegrationTests;

/// <summary>Uses the signed-in user in requests, and the default test user when a test reads the database directly.</summary>
public sealed class TestUser(ApiFactory factory, IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id => factory.UserFailure is { } failure
        ? throw failure
        : httpContextAccessor.HttpContext is null
            ? ApiFactory.UserId
            : new HttpContextUser(httpContextAccessor, new JobUser()).Id;
}
