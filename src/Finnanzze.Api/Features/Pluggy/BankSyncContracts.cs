using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Sync;

namespace Finnanzze.Api.Features.Pluggy;

/// <param name="IsConfigured">False while the Client ID and Secret are not set on the server.</param>
/// <param name="Connections">The connections of the user, with their Pluggy accounts.</param>
public sealed record BankConnectionsResponse(bool IsConfigured, IReadOnlyList<BankConnectionResponse> Connections);

public sealed record BankConnectionResponse(
    Guid Id,
    string Name,
    string ItemId,
    DateOnly ConsentExpiresOn,
    DateOnly HistoryFrom,
    string? Status,
    DateTimeOffset? PluggyUpdatedAt,
    DateTimeOffset? LastSyncedAt,
    string? LastError,
    IReadOnlyList<ExternalAccountResponse> Accounts);

public sealed record ExternalAccountResponse(
    Guid Id,
    string Name,
    AccountType SuggestedType,
    string? NumberEnd,
    string CurrencyCode,
    decimal Balance,
    ExternalAccountChoice Choice,
    Guid? AccountId);

/// <param name="Name">A name the user chooses, such as the bank.</param>
/// <param name="ItemId">The id copied from the Pluggy Passport.</param>
/// <param name="ConsentExpiresOn">Last day of the authorization, which the API does not tell (D-111).</param>
/// <param name="HistoryMonths">1, 3, 6 or 12 months back, or null for everything Pluggy has (D-113).</param>
public sealed record CreateBankConnectionRequest(string Name, string ItemId, DateOnly ConsentExpiresOn, int? HistoryMonths);

public sealed record UpdateBankConnectionRequest(string Name, DateOnly ConsentExpiresOn);

public enum ExternalAccountAction
{
    /// <summary>Creates an account of the app with the name, type and balance of the Pluggy account.</summary>
    Create = 1,

    /// <summary>Links to an account the user already has.</summary>
    Link = 2,
    Ignore = 3,
}

/// <param name="Action">What the Pluggy account becomes.</param>
/// <param name="AccountId">The account to link to, only with the Link action.</param>
public sealed record ChooseExternalAccountRequest(ExternalAccountAction Action, Guid? AccountId = null);

/// <summary>One sync of a connection, for its history (D-088).</summary>
public sealed record SyncRunResponse(
    Guid Id,
    SyncTrigger Trigger,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    int Imported,
    int Merged,
    string? ErrorCode);

/// <summary>A renewed authorization can come with another itemId (D-061).</summary>
/// <param name="ItemId">The new id copied from the Pluggy Passport.</param>
/// <param name="ConsentExpiresOn">Last day of the new authorization.</param>
public sealed record ChangeItemRequest(string ItemId, DateOnly ConsentExpiresOn);

/// <param name="ClientSecretExpiresOn">Last day of the Client Secret, or null while unknown (D-113).</param>
public sealed record PluggySettingsResponse(DateOnly? ClientSecretExpiresOn);

/// <param name="ClientSecretExpiresOn">Last day of the Client Secret, or null to stop the notices.</param>
public sealed record UpdatePluggySettingsRequest(DateOnly? ClientSecretExpiresOn);
