using AwesomeAssertions;
using Finnanzze.Api.Data.Configurations;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Data;

public sealed class PersistenceTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateOnly Date = new(2026, 11, 30);

    private readonly Account _bankA = Account.Create(UserId, "Bank A", AccountType.Checking, "BRL", 10m).Value;
    private readonly Account _bankB = Account.Create(UserId, "Bank B", AccountType.Checking, "BRL", 0m).Value;

    [Fact]
    public async Task Save_KeepsCentsAndDate_AndFillsInTheTimestamps()
    {
        var transaction = NewTransaction(_bankA, -1234567.89m);

        await SaveAsync(_bankA, transaction);

        var saved = await WithDbAsync(db => db.Transactions.SingleAsync(CancellationToken));
        saved.Amount.Should().Be(-1234567.89m);
        saved.Date.Should().Be(Date);
        saved.CreatedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        saved.UpdatedAt.Should().Be(saved.CreatedAt);
        saved.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Update_ChangesOnlyTheUpdatedTimestamp()
    {
        await SaveAsync(_bankA, NewTransaction(_bankA, 10m));
        var before = await WithDbAsync(db => db.Transactions.SingleAsync(CancellationToken));

        await WithDbAsync(async db =>
        {
            var transaction = await db.Transactions.SingleAsync(CancellationToken);
            db.Entry(transaction).Property(entity => entity.Description).CurrentValue = "Changed";
            return await db.SaveChangesAsync(CancellationToken);
        });

        var after = await WithDbAsync(db => db.Transactions.SingleAsync(CancellationToken));
        after.CreatedAt.Should().Be(before.CreatedAt);
        after.UpdatedAt.Should().BeAfter(before.UpdatedAt);
    }

    [Fact]
    public async Task Remove_HidesTheRow_WithoutDeletingIt()
    {
        await SaveAsync(_bankA, NewTransaction(_bankA, 10m));

        await WithDbAsync(async db =>
        {
            db.Remove(await db.Transactions.SingleAsync(CancellationToken));
            return await db.SaveChangesAsync(CancellationToken);
        });

        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(0);
        var hidden = await WithDbAsync(db => db.Transactions
            .IgnoreQueryFilters([EntityConfiguration<Transaction>.SoftDeleteFilter])
            .SingleAsync(CancellationToken));
        hidden.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Transfer_CannotUseATransactionTwice_UntilTheFirstOneIsUndone()
    {
        var outgoing = NewTransaction(_bankA, -300m);
        var firstIncoming = NewTransaction(_bankB, 300m);
        var secondIncoming = NewTransaction(_bankB, 300m);
        var first = Transfer.Create(outgoing, firstIncoming).Value;
        await SaveAsync(_bankA, _bankB, outgoing, firstIncoming, secondIncoming, first);

        var repeat = () => SaveAsync(Transfer.Create(outgoing, secondIncoming).Value);
        await repeat.Should().ThrowAsync<DbUpdateException>();

        await WithDbAsync(async db =>
        {
            db.Remove(await db.Transfers.SingleAsync(CancellationToken));
            return await db.SaveChangesAsync(CancellationToken);
        });
        await repeat.Should().NotThrowAsync();
    }

    private static Transaction NewTransaction(Account account, decimal amount) =>
        Transaction.Create(UserId, account.Id, amount, Date, "Test").Value;
}
