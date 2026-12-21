namespace Finnanzze.Domain.Sync;

/// <summary>What started a sync, shown in the history of the connection.</summary>
public enum SyncTrigger
{
    /// <summary>The job of every 6 hours (D-060).</summary>
    Job = 1,

    /// <summary>The "Buscar agora" button, adding a connection or choosing an account.</summary>
    Manual = 2,

    /// <summary>A webhook of Pluggy (D-113).</summary>
    Webhook = 3,
}

/// <summary>One sync of a connection, for the history the user reads when something goes wrong (D-088).</summary>
public sealed class SyncRun : Common.Entity
{
    public const int ErrorCodeMaxLength = 40;

    // Used by EF Core when it loads a run from the database
    private SyncRun()
    {
    }

    public Guid ConnectionId { get; private set; }

    public SyncTrigger Trigger { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public DateTimeOffset? FinishedAt { get; private set; }

    /// <summary>New transactions saved by this run.</summary>
    public int Imported { get; private set; }

    /// <summary>Manual transactions that took the data of an imported one (D-068).</summary>
    public int Merged { get; private set; }

    public string? ErrorCode { get; private set; }

    public static SyncRun Start(BankConnection connection, SyncTrigger trigger, DateTimeOffset now) =>
        new() { UserId = connection.UserId, ConnectionId = connection.Id, Trigger = trigger, StartedAt = now };

    public void Count(int imported, int merged)
    {
        Imported += imported;
        Merged += merged;
    }

    public void Finish(DateTimeOffset now, string? errorCode)
    {
        FinishedAt = now;
        ErrorCode = errorCode;
    }
}
