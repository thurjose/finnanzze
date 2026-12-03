namespace Finnanzze.Domain.Summaries;

/// <summary>The days the summary of the month adds up (D-108).</summary>
public static class SummaryPeriod
{
    /// <summary>From the first day of the month up to today. Future installments do not count yet.</summary>
    public static (DateOnly From, DateOnly To) MonthUpTo(DateOnly today) =>
        (new DateOnly(today.Year, today.Month, 1), today);

    /// <summary>
    /// The same days of the previous month, so the middle of a month is not compared with a whole one.
    /// A shorter previous month stops at its last day.
    /// </summary>
    public static (DateOnly From, DateOnly To) PreviousMonthUpTo(DateOnly today)
    {
        var from = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var lastDay = Math.Min(today.Day, DateTime.DaysInMonth(from.Year, from.Month));
        return (from, new DateOnly(from.Year, from.Month, lastDay));
    }
}
