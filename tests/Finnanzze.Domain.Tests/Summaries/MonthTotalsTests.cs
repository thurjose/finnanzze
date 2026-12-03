using AwesomeAssertions;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Summaries;
using Xunit;

namespace Finnanzze.Domain.Tests.Summaries;

public class MonthTotalsTests
{
    private static readonly Guid Food = Guid.CreateVersion7();
    private static readonly Guid Home = Guid.CreateVersion7();
    private static readonly Guid Salary = Guid.CreateVersion7();

    [Fact]
    public void From_SplitsIncomeAndExpenses_AndAddsUpEachCategory()
    {
        var totals = MonthTotals.From(
        [
            new(2400m, Salary, CategoryKind.Income),
            new(-650m, Home, CategoryKind.Expense),
            new(-40m, Food, CategoryKind.Expense),
            new(-60m, Food, CategoryKind.Expense),
        ]);

        totals.Income.Should().Be(2400m);
        totals.Expenses.Should().Be(750m);
        totals.ByCategory.Should().Equal(new CategoryTotal(Home, 650m), new CategoryTotal(Food, 100m));
    }

    [Fact]
    public void From_WithARefundInAnExpenseCategory_TakesItOffTheExpenses()
    {
        var totals = MonthTotals.From(
        [
            new(-100m, Food, CategoryKind.Expense),
            new(30m, Food, CategoryKind.Expense),
        ]);

        totals.Income.Should().Be(0m);
        totals.Expenses.Should().Be(70m);
        totals.ByCategory.Should().Equal(new CategoryTotal(Food, 70m));
    }

    [Fact]
    public void From_WithoutCategory_CountsMoneyInAsIncomeAndMoneyOutAsExpense()
    {
        var totals = MonthTotals.From(
        [
            new(35m, null, null),
            new(-67.35m, null, null),
        ]);

        totals.Income.Should().Be(35m);
        totals.Expenses.Should().Be(67.35m);
        totals.ByCategory.Should().Equal(new CategoryTotal(null, 67.35m));
    }

    [Fact]
    public void From_LeavesOutACategoryWhoseRefundsCoverThePurchases()
    {
        var totals = MonthTotals.From(
        [
            new(-50m, Food, CategoryKind.Expense),
            new(50m, Food, CategoryKind.Expense),
        ]);

        totals.ByCategory.Should().BeEmpty();
    }
}
