using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Features.Summary;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Features;

public sealed class SummaryApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly DateOnly Today = TimeProvider.System.Today();
    private static readonly DateOnly Month = new(Today.Year, Today.Month, 1);

    private readonly Account _bank = Account.Create(UserId, "Bank", AccountType.Checking, "BRL", 1000m).Value;
    private readonly Account _card = Account.Create(UserId, "Card", AccountType.CreditCard, "BRL", 0m).Value;
    private readonly Category _food = Category.Create(UserId, "Food", CategoryKind.Expense, "utensils", "#5A6B85").Value;
    private readonly Category _salary = Category.Create(UserId, "Salary", CategoryKind.Income, "briefcase", "#5A6B85").Value;

    [Fact]
    public async Task Get_AddsUpTheMonthUpToToday_WithoutTransfersOrFutureInstallments()
    {
        var salary = Create(_bank, 2400m, Month, "Salary", _salary);
        var lunch = Create(_card, -48.90m, Month, "Lunch", _food);
        var refund = Create(_card, 10m, Month, "Refund", _food);
        var unknown = Create(_bank, -67.35m, Month, "PAG*LOJA");
        var future = Create(_card, -250m, Today.AddDays(1), "Installment", _food);
        var lastMonth = Create(_card, -30m, Month.AddMonths(-1), "Last month", _food);
        var outgoing = Create(_bank, -300m, Month, "Bill payment");
        var incoming = Create(_card, 300m, Month, "Bill payment");
        await SaveAsync(_bank, _card, _food, _salary);
        await SaveAsync(salary, lunch, refund, unknown, future, lastMonth, outgoing, incoming);
        await SaveAsync(Transfer.Create(outgoing, incoming).Value);

        var summary = await GetAsync();

        summary.Month.Should().Be(Month);
        summary.Income.Should().Be(2400m);
        summary.Expenses.Should().Be(106.25m);
        summary.PreviousExpenses.Should().Be(30m);
        summary.Categories.Should().Equal(
            new CategorySpendingResponse(null, 67.35m), new CategorySpendingResponse(_food.Id, 38.90m));
        summary.Uncategorized.Should().Be(1);
    }

    [Fact]
    public async Task Get_LeavesOutAccountsInAnotherCurrency_AndOtherUsers()
    {
        var dollars = Account.Create(UserId, "Wise", AccountType.Checking, "USD", 0m).Value;
        var otherUserId = await CreateOtherUserAsync();
        var other = Account.Create(otherUserId, "Other", AccountType.Checking, "BRL", 0m).Value;
        await SaveAsync(dollars, other);
        await SaveAsync(
            Create(dollars, -20m, Month, "Coffee"),
            Transaction.Create(otherUserId, other.Id, -99m, Month, "Not mine").Value);

        var summary = await GetAsync();

        summary.Expenses.Should().Be(0m);
        summary.Categories.Should().BeEmpty();
    }

    private static Transaction Create(
        Account account, decimal amount, DateOnly date, string description, Category? category = null)
    {
        var transaction = Transaction.Create(UserId, account.Id, amount, date, description).Value;
        transaction.Categorize(category?.Id);
        return transaction;
    }

    private async Task<MonthSummaryResponse> GetAsync() =>
        (await Client.GetFromJsonAsync<MonthSummaryResponse>("/api/summary", ApiAssertions.Json, CancellationToken))!;
}
