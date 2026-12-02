using System.Globalization;
using AwesomeAssertions;
using Finnanzze.Domain.CreditCards;
using Xunit;

namespace Finnanzze.Domain.Tests.CreditCards;

public class BillCycleTests
{
    [Theory]
    [InlineData("2026-11-24", 25, "2026-11-25")]
    [InlineData("2026-11-25", 25, "2026-12-25")] // on the closing day it already goes to the next bill
    [InlineData("2026-11-26", 25, "2026-12-25")]
    [InlineData("2026-12-31", 25, "2027-01-25")]
    [InlineData("2026-02-10", 31, "2026-02-28")] // a month without the day closes on its last one
    [InlineData("2026-02-28", 31, "2026-03-31")]
    public void ClosingDateFor_FindsTheBillOfAPurchase(string purchase, int closingDay, string expected)
    {
        BillCycle.ClosingDateFor(DateOnly.Parse(purchase, CultureInfo.InvariantCulture), closingDay).Should().Be(DateOnly.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("2026-11-25", 5, "2026-12-05")]
    [InlineData("2026-11-03", 10, "2026-11-10")]
    [InlineData("2026-12-25", 5, "2027-01-05")]
    [InlineData("2026-01-31", 31, "2026-02-28")]
    public void DueDateFor_IsTheFirstDueDayAfterTheClosing(string closing, int dueDay, string expected)
    {
        BillCycle.DueDateFor(DateOnly.Parse(closing, CultureInfo.InvariantCulture), dueDay).Should().Be(DateOnly.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ClosingDateAfter_AdvancesMonthByMonth_WithoutLosingTheDay()
    {
        var january = new DateOnly(2026, 1, 31);

        var dates = Enumerable.Range(0, 4).Select(cycles => BillCycle.ClosingDateAfter(january, cycles, 31));

        dates.Should().Equal(
            new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30));
    }
}
