using Finnanzze.Api.Users;

namespace Finnanzze.Api.IntegrationTests;

public sealed class TestUser : ICurrentUser
{
    private Guid _id = Guid.CreateVersion7();

    /// <summary>When set, reading the user throws it: the way to cause an unexpected error in any endpoint.</summary>
    public Exception? Failure { get; set; }

    public Guid Id
    {
        get => Failure is null ? _id : throw Failure;
        set => _id = value;
    }
}
