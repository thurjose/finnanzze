using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Sync;

/// <summary>
/// One connection of Meu Pluggy, identified by the itemId the user copies from the Passport (D-113).
/// It keeps what the API does not say, such as when the authorization ends (D-111), and how the last sync went.
/// </summary>
public sealed class BankConnection : Entity
{
    public const int NameMaxLength = 40;
    public const int ItemIdMaxLength = 64;

    // Used by EF Core when it loads a connection from the database
    private BankConnection()
    {
    }

    /// <summary>A name the user chooses, such as the bank, since every item comes from the MeuPluggy connector.</summary>
    public string Name { get; private set; } = string.Empty;

    public string ItemId { get; private set; } = string.Empty;

    /// <summary>Last day of the authorization, typed by the user. The API answers 9999-12-31 (D-111).</summary>
    public DateOnly ConsentExpiresOn { get; private set; }

    /// <summary>First day asked in every sync, chosen when the connection was added (D-063).</summary>
    public DateOnly HistoryFrom { get; private set; }

    /// <summary>Status of the item at Pluggy in the last sync, such as UPDATED or LOGIN_ERROR.</summary>
    public string? Status { get; private set; }

    /// <summary>When Pluggy last refreshed the data from the bank, which happens once a day.</summary>
    public DateTimeOffset? PluggyUpdatedAt { get; private set; }

    /// <summary>When this app last read the connection without an error.</summary>
    public DateTimeOffset? LastSyncedAt { get; private set; }

    /// <summary>Error code of the last failed sync, or null when the last one worked.</summary>
    public string? LastError { get; private set; }

    public static bool IsValidItemId(string itemId) =>
        itemId.Length is > 0 and <= ItemIdMaxLength && !itemId.Any(char.IsWhiteSpace);

    public static Result<BankConnection> Create(
        Guid userId, string name, string itemId, DateOnly consentExpiresOn, DateOnly historyFrom)
    {
        itemId = itemId.Trim();
        if (!IsValidItemId(itemId))
        {
            return Result.Failure<BankConnection>(SyncErrors.InvalidItemId);
        }

        if (historyFrom > consentExpiresOn)
        {
            return Result.Failure<BankConnection>(SyncErrors.InvalidHistory);
        }

        var connection = new BankConnection { UserId = userId, ItemId = itemId, HistoryFrom = historyFrom };
        return connection.Update(name, consentExpiresOn) is { } error
            ? Result.Failure<BankConnection>(error)
            : Result.Success(connection);
    }

    /// <returns>The error that kept the connection unchanged, or null when it was updated.</returns>
    public DomainError? Update(string name, DateOnly consentExpiresOn)
    {
        name = name.Trim();
        if (name.Length is 0 or > NameMaxLength)
        {
            return SyncErrors.InvalidName;
        }

        if (consentExpiresOn < HistoryFrom)
        {
            return SyncErrors.InvalidConsentExpiry;
        }

        Name = name;
        ConsentExpiresOn = consentExpiresOn;
        return null;
    }

    /// <summary>
    /// Points the connection at the item of a renewed authorization, which can have another id (D-061). The
    /// accounts and transactions of the new item are matched to the old ones by their attributes on the next sync.
    /// </summary>
    /// <returns>The error that kept the connection unchanged, or null when it was changed.</returns>
    public DomainError? ChangeItem(string itemId, DateOnly consentExpiresOn)
    {
        itemId = itemId.Trim();
        if (!IsValidItemId(itemId))
        {
            return SyncErrors.InvalidItemId;
        }

        if (consentExpiresOn < HistoryFrom)
        {
            return SyncErrors.InvalidConsentExpiry;
        }

        ItemId = itemId;
        ConsentExpiresOn = consentExpiresOn;
        Status = null;
        LastError = null;
        return null;
    }

    public void RecordSuccess(string status, DateTimeOffset? pluggyUpdatedAt, DateTimeOffset now)
    {
        Status = status;
        PluggyUpdatedAt = pluggyUpdatedAt;
        LastSyncedAt = now;
        LastError = null;
    }

    public void RecordFailure(string errorCode) => LastError = errorCode;
}
