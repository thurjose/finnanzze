namespace Finnanzze.Api.Features.Summary;

/// <summary>The current month up to today, in reais (D-108).</summary>
/// <param name="Month">First day of the month.</param>
/// <param name="Today">The last day counted.</param>
/// <param name="Income">Money in, without transfers.</param>
/// <param name="Expenses">Money out, without transfers and less the refunds.</param>
/// <param name="PreviousExpenses">Money out in the previous month, up to the same day.</param>
/// <param name="Categories">Spending per category, the highest first. A null id is the spending without category.</param>
/// <param name="Uncategorized">Transactions of the month without category, waiting for a review.</param>
public sealed record MonthSummaryResponse(
    DateOnly Month,
    DateOnly Today,
    decimal Income,
    decimal Expenses,
    decimal PreviousExpenses,
    IReadOnlyList<CategorySpendingResponse> Categories,
    int Uncategorized);

public sealed record CategorySpendingResponse(Guid? CategoryId, decimal Amount);
