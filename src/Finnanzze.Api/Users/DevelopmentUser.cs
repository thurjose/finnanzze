namespace Finnanzze.Api.Users;

/// <summary>
/// Stands in for the signed-in user until authentication exists.
/// It only works in development, so an instance published too early exposes no data.
/// </summary>
public sealed class DevelopmentUser(IConfiguration configuration, IHostEnvironment environment) : ICurrentUser
{
    public Guid Id => environment.IsDevelopment()
        ? configuration.GetValue<Guid>("DevelopmentUserId")
        : throw new InvalidOperationException("There is no authentication yet: the API only works in development.");
}
