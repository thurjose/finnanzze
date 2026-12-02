using AwesomeAssertions;
using Finnanzze.Api.Demo;
using Finnanzze.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Demo;

public sealed class DemoSeederTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly DateOnly Today = new(2026, 12, 2);

    [Fact]
    public async Task Seed_OnAnEmptyDatabase_CreatesSixMonthsOfHistoryUpToToday()
    {
        var seeded = await SeedAsync();

        seeded.Should().BeTrue();
        var dates = await WithDbAsync(db => db.Transactions.Select(item => item.Date).ToListAsync(CancellationToken));
        dates.Should().OnlyContain(date => date <= Today);
        dates.Select(date => (date.Year, date.Month)).Distinct().Should().HaveCount(6);
        (await WithDbAsync(db => db.Transfers.CountAsync(CancellationToken))).Should().BePositive();
        (await WithDbAsync(db => db.Transactions.CountAsync(item => item.CategoryId == null, CancellationToken)))
            .Should().BePositive("the review queue needs something to show");
    }

    [Fact]
    public async Task Seed_NamesTheCategoriesInPortuguese_LikeTheDescriptions()
    {
        await SeedAsync();

        var names = await WithDbAsync(db => db.Categories.Select(item => item.Name).ToListAsync(CancellationToken));
        names.Should().Contain("Alimentação");
    }

    [Fact]
    public async Task Seed_OnTheFirstDayOfTheMonth_AlreadyHasAnExpenseToShow()
    {
        var firstDay = new DateOnly(2026, 12, 1);

        await WithDbAsync(db => DemoSeeder.SeedAsync(db, UserId, firstDay, CancellationToken));

        (await WithDbAsync(db => db.Transactions.CountAsync(
            item => item.Date == firstDay && item.CategoryId != null && item.Amount < 0, CancellationToken)))
            .Should().BePositive();
    }

    [Fact]
    public async Task Seed_WhenTheDatabaseHasDataOfAnyUser_ChangesNothing()
    {
        await SaveAsync(Account.Create(Guid.CreateVersion7(), "Real", AccountType.Checking, "BRL", 0m).Value);

        var seeded = await SeedAsync();

        seeded.Should().BeFalse();
        (await WithDbAsync(db => db.Accounts.IgnoreQueryFilters().CountAsync(CancellationToken))).Should().Be(1);
        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(0);
    }

    [Fact]
    public async Task Seed_WhenTheOnlyDataIsSoftDeleted_StillChangesNothing()
    {
        await SaveAsync(Account.Create(UserId, "Real", AccountType.Checking, "BRL", 0m).Value);
        await WithDbAsync(async db =>
        {
            db.Remove(await db.Accounts.SingleAsync(CancellationToken));
            return await db.SaveChangesAsync(CancellationToken);
        });

        (await SeedAsync()).Should().BeFalse();
    }

    private Task<bool> SeedAsync() => WithDbAsync(db => DemoSeeder.SeedAsync(db, UserId, Today, CancellationToken));
}
