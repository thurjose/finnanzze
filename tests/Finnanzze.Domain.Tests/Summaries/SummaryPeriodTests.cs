using AwesomeAssertions;
using Finnanzze.Domain.Summaries;
using Xunit;

namespace Finnanzze.Domain.Tests.Summaries;

public class SummaryPeriodTests
{
    [Theory]
    [InlineData("2026-12-03", "2026-11-01", "2026-11-03")]
    [InlineData("2027-03-31", "2027-02-01", "2027-02-28")]
    [InlineData("2027-01-15", "2026-12-01", "2026-12-15")]
    public void PreviousMonthUpTo_StopsOnTheSameDay_OrAtTheEndOfAShorterMonth(string today, string from, string to)
    {
        var period = SummaryPeriod.PreviousMonthUpTo(Parse(today));

        period.Should().Be((Parse(from), Parse(to)));
    }

    [Fact]
    public void MonthUpTo_StartsOnTheFirstDay()
    {
        SummaryPeriod.MonthUpTo(Parse("2026-12-03")).Should().Be((Parse("2026-12-01"), Parse("2026-12-03")));
    }

    private static DateOnly Parse(string date) => DateOnly.ParseExact(date, "yyyy-MM-dd", null);
}
