namespace Finnanzze.Domain.CreditCards;

/// <summary>Date rules of a credit card that closes and is due on fixed days of the month.</summary>
public static class BillCycle
{
    /// <summary>Closing date of the bill of a purchase. On the closing day it already goes to the next bill (D-107).</summary>
    public static DateOnly ClosingDateFor(DateOnly purchaseDate, int closingDay) => NextDay(purchaseDate, closingDay);

    /// <summary>The first due day after the closing.</summary>
    public static DateOnly DueDateFor(DateOnly closingDate, int dueDay) => NextDay(closingDate, dueDay);

    /// <summary>Closing date some bills ahead. It starts from the month, so a short one does not change the next ones.</summary>
    public static DateOnly ClosingDateAfter(DateOnly closingDate, int cycles, int closingDay) =>
        DayOfMonth(FirstOfMonth(closingDate).AddMonths(cycles), closingDay);

    private static DateOnly NextDay(DateOnly after, int day)
    {
        var sameMonth = DayOfMonth(FirstOfMonth(after), day);
        return sameMonth > after ? sameMonth : DayOfMonth(FirstOfMonth(after).AddMonths(1), day);
    }

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private static DateOnly DayOfMonth(DateOnly month, int day) =>
        new(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));
}
