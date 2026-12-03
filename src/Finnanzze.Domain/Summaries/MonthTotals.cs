using Finnanzze.Domain.Categories;

namespace Finnanzze.Domain.Summaries;

/// <summary>A transaction as the summary sees it. Transfers are left out before it gets here (D-108).</summary>
/// <param name="Amount">Positive when money comes in, negative when it goes out.</param>
/// <param name="CategoryId">Null when the transaction has no category.</param>
/// <param name="Kind">The kind of the category, or null without one.</param>
public sealed record SummaryEntry(decimal Amount, Guid? CategoryId, CategoryKind? Kind);

/// <summary>How much went to one category. A null id stands for the transactions without category.</summary>
public sealed record CategoryTotal(Guid? CategoryId, decimal Amount);

/// <summary>Money in, money out and the spending per category of a period.</summary>
public sealed record MonthTotals(decimal Income, decimal Expenses, IReadOnlyList<CategoryTotal> ByCategory)
{
    public static MonthTotals From(IEnumerable<SummaryEntry> entries)
    {
        var income = 0m;
        var spending = new List<CategoryTotal>();

        foreach (var entry in entries)
        {
            if (IsIncome(entry))
            {
                income += entry.Amount;
            }
            else
            {
                // A refund is positive, so it takes its amount off the spending (D-010)
                spending.Add(new CategoryTotal(entry.CategoryId, -entry.Amount));
            }
        }

        var byCategory = spending
            .GroupBy(item => item.CategoryId)
            .Select(group => new CategoryTotal(group.Key, group.Sum(item => item.Amount)))
            .Where(total => total.Amount > 0)
            .OrderByDescending(total => total.Amount)
            .ToList();

        return new MonthTotals(income, spending.Sum(item => item.Amount), byCategory);
    }

    // Without a category, the sign is all there is to go by
    private static bool IsIncome(SummaryEntry entry) =>
        entry.Kind == CategoryKind.Income || (entry.Kind is null && entry.Amount > 0);
}
