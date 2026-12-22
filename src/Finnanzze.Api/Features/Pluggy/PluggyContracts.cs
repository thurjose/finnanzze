namespace Finnanzze.Api.Features.Pluggy;

// The shapes Pluggy answers with, only with the fields the app reads. Unknown fields are ignored, since Pluggy
// adds fields without notice. Field names and meanings were checked against the real data in step 2 (D-111).

public sealed record PluggyItem(
    string Id,
    string Status,
    string? ExecutionStatus,
    DateTimeOffset? LastUpdatedAt,
    DateTimeOffset? NextAutoSyncAt,
    PluggyError? Error,
    PluggyConnector? Connector);

public sealed record PluggyConnector(string Name);

public sealed record PluggyError(string Code, string? Message);

public sealed record PluggyAccount(
    string Id,
    string Type,
    string? Subtype,
    string Name,
    string? Number,
    string CurrencyCode,
    decimal Balance,
    PluggyCreditData? CreditData);

public sealed record PluggyCreditData(
    DateTimeOffset? BalanceCloseDate,
    DateTimeOffset? BalanceDueDate,
    decimal? CreditLimit);

public sealed record PluggyTransaction(
    string Id,
    string? Description,
    decimal Amount,
    string CurrencyCode,
    DateTimeOffset Date,
    string Type,
    string Status,
    string? Category,
    string? CategoryId,
    string? OperationType,
    PluggyPaymentData? PaymentData,
    PluggyCreditCardMetadata? CreditCardMetadata);

public sealed record PluggyPaymentData(PluggyParty? Payer, PluggyParty? Receiver);

public sealed record PluggyParty(PluggyDocument? DocumentNumber);

public sealed record PluggyDocument(string? Type, string? Value);

public sealed record PluggyCreditCardMetadata(
    int? InstallmentNumber,
    int? TotalInstallments,
    DateTimeOffset? PurchaseDate,
    string? BillId);

/// <summary>A category of Pluggy's tree (D-064), from GET /categories.</summary>
/// <param name="Id">Such as 05000000.</param>
/// <param name="Description">The name in English.</param>
/// <param name="DescriptionTranslated">The name in Portuguese, optional in the documentation.</param>
/// <param name="ParentId">The category one level up, absent at the top of the tree.</param>
public sealed record PluggyCategory(string Id, string Description, string? DescriptionTranslated, string? ParentId);

/// <summary>Accounts come in numbered pages.</summary>
internal sealed record PluggyPage<T>(IReadOnlyList<T> Results, int TotalPages);

/// <summary>Transactions come by cursor: Next is the query of the following page, or null on the last one.</summary>
internal sealed record PluggyCursorPage<T>(IReadOnlyList<T> Results, string? Next);

internal sealed record PluggyAuthResponse(string ApiKey);
