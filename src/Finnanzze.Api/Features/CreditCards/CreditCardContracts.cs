namespace Finnanzze.Api.Features.CreditCards;

/// <summary>The settings are null until the user fills them in. The used limit includes future installments.</summary>
public sealed record CreditCardResponse(
    Guid AccountId,
    string Name,
    string CurrencyCode,
    decimal? Limit,
    int? ClosingDay,
    int? DueDay,
    decimal UsedLimit);

public sealed record SaveCreditCardRequest(decimal Limit, int ClosingDay, int DueDay);

public enum BillStatus
{
    /// <summary>Only has installments that will still be charged.</summary>
    Future = 1,
    Open = 2,
    Closed = 3,
    Paid = 4,
}

public sealed record BillResponse(
    Guid Id, Guid AccountId, DateOnly ClosingDate, DateOnly DueDate, BillStatus Status, decimal Total, decimal Paid);

public sealed record PayBillRequest(Guid FromAccountId, decimal Amount, DateOnly Date, string Description);
