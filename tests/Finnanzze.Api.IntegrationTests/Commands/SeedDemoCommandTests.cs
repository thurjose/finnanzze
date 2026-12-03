using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Commands;
using Finnanzze.Api.Demo;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Commands;

public sealed class SeedDemoCommandTests(ApiFactory factory) : IntegrationTest(factory)
{
    protected override bool StartsWithUser => false;

    [Fact]
    public async Task Run_OnAnEmptyDatabase_CreatesAnAccountThatCanSignInAndSeeTheData()
    {
        using var output = new StringWriter(CultureInfo.InvariantCulture);

        (await SeedDemoCommand.RunAsync(Factory.Services, output)).Should().Be(0);

        var password = output.ToString().Trim().Split(' ')[^1];
        using var login = await Client.PostAsJsonAsync(
            "/api/auth/login", new { email = SeedDemoCommand.Email, password, keepSignedIn = false }, CancellationToken);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client.GetStringAsync("/api/accounts", CancellationToken)).Should().Contain("Banco A");
    }

    [Fact]
    public async Task Run_WhenTheInstanceHasAnAccount_ChangesNothing()
    {
        await CreateOtherUserAsync();
        using var output = new StringWriter(CultureInfo.InvariantCulture);

        (await SeedDemoCommand.RunAsync(Factory.Services, output)).Should().Be(1);

        (await WithDbAsync(db => db.Users.CountAsync(CancellationToken))).Should().Be(1);
        (await WithDbAsync(db => db.Accounts.IgnoreQueryFilters().CountAsync(CancellationToken))).Should().Be(0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    public async Task Seed_CreatesSixMonthsOfHistoryUpToToday_InPortuguese(int day)
    {
        var today = new DateOnly(2026, 12, day);
        await Factory.CreateUserAsync(UserId, ApiFactory.Email);

        await WithDbAsync(async db =>
        {
            await DemoSeeder.SeedAsync(db, UserId, today, CancellationToken);
            return true;
        });

        var transactions = await WithDbAsync(db => db.Transactions.ToListAsync(CancellationToken));
        transactions.Should().OnlyContain(item => item.Date <= today);
        transactions.Select(item => (item.Date.Year, item.Date.Month)).Distinct().Should().HaveCount(6);
        transactions.Should().Contain(item => item.CategoryId == null, "the review queue needs something to show");
        transactions.Should().Contain(
            item => item.Date.Month == 12 && item.CategoryId != null && item.Amount < 0, "the month is never empty");
        (await WithDbAsync(db => db.Transfers.CountAsync(CancellationToken))).Should().BePositive();
        (await WithDbAsync(db => db.Categories.AnyAsync(item => item.Name == "Alimentação", CancellationToken)))
            .Should().BeTrue();
    }
}
