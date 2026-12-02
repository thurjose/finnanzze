namespace Finnanzze.Api.Users;

/// <summary>Owner of the data that the current request can see and change.</summary>
public interface ICurrentUser
{
    Guid Id { get; }
}
