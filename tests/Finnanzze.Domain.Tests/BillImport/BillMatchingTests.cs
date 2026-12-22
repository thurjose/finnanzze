using AwesomeAssertions;
using Finnanzze.Domain.BillImport;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.BillImport;

public class BillMatchingTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid CardId = Guid.CreateVersion7();
    private static readonly DateOnly Day = new(2026, 12, 14);

    private static BillLine Line(decimal amount, int daysLater = 0, int? number = null, int? count = null) =>
        new(Day.AddDays(daysLater), "LOJA", amount, number, count, false);

    private static Transaction Manual(decimal amount, int daysLater = 0) =>
        Transaction.Create(UserId, CardId, amount, Day.AddDays(daysLater), "Typed").Value;

    private static IReadOnlyList<BillMatch> Classify(
        IReadOnlyList<BillLine> lines, IReadOnlyList<Transaction> transactions, ISet<string>? known = null, Dictionary<Guid, int>? counts = null)
    {
        var keys = BillLineKeys.For(lines);
        return BillMatching.Classify(lines, keys, new HashSet<string>(known ?? new HashSet<string>()), transactions, counts ?? []);
    }

    [Fact]
    public void Classify_TakesTheOnlyManualTransactionUpToTwoDaysAway()
    {
        var typed = Manual(-18.50m, daysLater: -2);

        Classify([Line(-18.50m)], [typed]).Single().Should().Be(new BillMatch(BillLineStatus.Manual, typed));
    }

    [Theory]
    [InlineData(-18.51, 0)]
    [InlineData(-18.50, 3)]
    public void Classify_WithAnotherAmountOrTooFar_IsNew(decimal amount, int daysLater) =>
        Classify([Line(-18.50m)], [Manual(amount, daysLater)]).Single().Status.Should().Be(BillLineStatus.New);

    [Fact]
    public void Classify_WithTwoManualCandidates_SendsTheLineToTheReview() =>
        Classify([Line(-10m)], [Manual(-10m), Manual(-10m, 1)]).Single().Status.Should().Be(BillLineStatus.Ambiguous);

    [Fact]
    public void Classify_WhenOneManualCouldBeTwoLines_AssumesNeither()
    {
        var statuses = Classify([Line(-10m), Line(-10m, 1)], [Manual(-10m)]).Select(match => match.Status);

        statuses.Should().Equal(BillLineStatus.Ambiguous, BillLineStatus.Ambiguous);
    }

    [Fact]
    public void Classify_LeavesOutALineAlreadyImported()
    {
        var lines = new[] { Line(-10m) };

        Classify(lines, [Manual(-10m)], known: new HashSet<string>(BillLineKeys.For(lines))).Single().Status
            .Should().Be(BillLineStatus.Imported);
    }

    [Fact]
    public void Classify_ConfirmsTheInstallmentOfAPurchaseAlreadyTyped()
    {
        var plan = InstallmentPurchase.Create(UserId, CardId, null, 300m, 3, Day.AddMonths(-1), "Loja").Value;
        var second = plan.Installments[1];

        var match = Classify([Line(second.Amount, number: 2, count: 3)], plan.Installments, counts: new() { [plan.Purchase.Id] = 3 });

        match.Single().Should().Be(new BillMatch(BillLineStatus.Installment, second));
    }

    [Fact]
    public void Classify_AnInstallmentOfAnotherPurchaseSize_IsNew()
    {
        var plan = InstallmentPurchase.Create(UserId, CardId, null, 300m, 3, Day.AddMonths(-1), "Loja").Value;

        var match = Classify([Line(plan.Installments[1].Amount, number: 2, count: 10)], plan.Installments, counts: new() { [plan.Purchase.Id] = 3 });

        match.Single().Status.Should().Be(BillLineStatus.New, "the bill says 2 of 10, the purchase has 3");
    }

    [Fact]
    public void Classify_NeverTakesAnInstallmentAsAManualTransaction()
    {
        var plan = InstallmentPurchase.Create(UserId, CardId, null, 300m, 3, Day, "Loja").Value;

        Classify([Line(plan.Installments[0].Amount)], plan.Installments, counts: new() { [plan.Purchase.Id] = 3 })
            .Single().Status.Should().Be(BillLineStatus.New);
    }
}
