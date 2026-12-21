namespace Finnanzze.Api.Users;

/// <summary>
/// The owner a background job is working for in its scope. With it set, the owner filters of the database apply
/// as in a request, so a job that syncs one user's bank cannot touch another user's data by mistake.
/// </summary>
public sealed class JobUser
{
    public Guid? Id { get; set; }
}
