using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Summaries;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Summary;

public sealed class SummaryService(FinnanzzeDbContext db, TimeProvider timeProvider)
{
    // There is no currency conversion (D-005), so only one currency can be added up
    private const string Currency = "BRL";

    public async Task<MonthSummaryResponse> GetCurrentMonthAsync(CancellationToken cancellationToken)
    {
        var today = timeProvider.Today();
        var (month, _) = SummaryPeriod.MonthUpTo(today);
        var (previousFrom, previousTo) = SummaryPeriod.PreviousMonthUpTo(today);

        var entries = await LoadAsync(month, today, cancellationToken);
        var previous = await LoadAsync(previousFrom, previousTo, cancellationToken);
        var totals = MonthTotals.From(entries);

        return new MonthSummaryResponse(
            month,
            today,
            totals.Income,
            totals.Expenses,
            MonthTotals.From(previous).Expenses,
            [.. totals.ByCategory.Select(total => new CategorySpendingResponse(total.CategoryId, total.Amount))],
            entries.Count(entry => entry.CategoryId is null));
    }

    private Task<List<SummaryEntry>> LoadAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        db.Transactions
            .Where(transaction => transaction.Date >= from && transaction.Date <= to)
            .Where(transaction => db.Accounts.Any(
                account => account.Id == transaction.AccountId && account.CurrencyCode == Currency))
            .Where(transaction => !db.Transfers.Any(transfer =>
                transfer.OutgoingTransactionId == transaction.Id || transfer.IncomingTransactionId == transaction.Id))
            .Select(transaction => new SummaryEntry(
                transaction.Amount,
                transaction.CategoryId,
                db.Categories
                    .Where(category => category.Id == transaction.CategoryId)
                    .Select(category => (CategoryKind?)category.Kind)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
}
