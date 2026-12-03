namespace Finnanzze.Api.Features.Transactions;

/// <summary>The amount is positive when money comes in and negative when it goes out.</summary>
public sealed record CreateTransactionRequest(
    Guid AccountId, Guid? CategoryId, decimal Amount, DateOnly Date, string Description);

public sealed record UpdateTransactionRequest(Guid? CategoryId, decimal Amount, DateOnly Date, string Description);

public sealed record ListTransactionsRequest(
    DateOnly? From,
    DateOnly? To,
    Guid? AccountId,
    Guid? CategoryId,
    Guid? BillId = null,
    int Page = 1,
    int PageSize = 50);

public sealed record TransactionResponse(
    Guid Id, Guid AccountId, Guid? CategoryId, decimal Amount, DateOnly Date, string Description,
    Guid? TransferId,
    Guid? InstallmentPurchaseId,
    int? InstallmentNumber,
    int? InstallmentCount);

public sealed record TransactionPage(IReadOnlyList<TransactionResponse> Items, int Page, int PageSize, int TotalItems);
