using Finnanzze.Api.Users;

namespace Finnanzze.Api.IntegrationTests;

public sealed class TestUser : ICurrentUser
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
}
