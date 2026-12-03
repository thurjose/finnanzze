using AwesomeAssertions;
using Finnanzze.Domain.Notifications;
using Xunit;

namespace Finnanzze.Domain.Tests.Notifications;

public class BillRemindersTests
{
    private static readonly DateOnly Closing = new(2026, 12, 25);
    private static readonly DateOnly Due = new(2027, 1, 5);

    [Theory]
    [InlineData("2026-12-21", false)]
    [InlineData("2026-12-22", true)]
    [InlineData("2026-12-24", true)]
    [InlineData("2026-12-25", false)]
    public void For_WarnsAboutTheClosing_InTheThreeDaysBefore(string today, bool warns)
    {
        var reminders = BillReminders.For(Closing, Due, total: 300m, paid: 0m, Parse(today));

        reminders.Contains(NotificationType.BillClosing).Should().Be(warns);
    }

    [Theory]
    [InlineData("2027-01-01", 0, false)]
    [InlineData("2027-01-02", 0, true)]
    [InlineData("2027-01-05", 0, true)]
    [InlineData("2027-01-06", 0, false)]
    [InlineData("2027-01-03", 300, false)]
    [InlineData("2027-01-03", 100, true)]
    public void For_WarnsAboutTheDueDate_UnlessTheBillIsPaid(string today, int paid, bool warns)
    {
        var reminders = BillReminders.For(Closing, Due, total: 300m, paid, Parse(today));

        reminders.Contains(NotificationType.BillDue).Should().Be(warns);
    }

    [Fact]
    public void For_AnEmptyBill_WarnsAboutNothing()
    {
        BillReminders.For(Closing, Due, total: 0m, paid: 0m, new DateOnly(2026, 12, 23)).Should().BeEmpty();
    }

    private static DateOnly Parse(string date) => DateOnly.ParseExact(date, "yyyy-MM-dd", null);
}
