using AwesomeAssertions;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Sync;

public class ManualMatchingTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();
    private static readonly DateOnly Day = new(2026, 12, 15);
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    private static Transaction Manual(decimal amount = -50m, int days = 0, Guid? accountId = null) =>
        Transaction.Create(UserId, accountId ?? AccountId, amount, Day.AddDays(days), "Lunch").Value;

    private static Transaction Imported(decimal amount = -50m, int days = 0, string externalId = "tx-1") =>
        Transaction.CreateImported(
            UserId, AccountId, new ImportedData(externalId, amount, Day.AddDays(days), "RESTAURANT", false, null, false, null)).Value;

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(-2)]
    public void AreCandidates_WithTheSameAmountUpToTwoDaysApart_IsTrue(int days) =>
        ManualMatching.AreCandidates(Manual(), Imported(days: days)).Should().BeTrue();

    [Theory]
    [InlineData(3)]
    [InlineData(-3)]
    public void AreCandidates_ThreeDaysApart_IsFalse(int days) =>
        ManualMatching.AreCandidates(Manual(), Imported(days: days)).Should().BeFalse();

    [Theory]
    [InlineData(-50.01)]
    [InlineData(50)]
    public void AreCandidates_WithAnotherAmountOrSign_IsFalse(decimal amount) =>
        ManualMatching.AreCandidates(Manual(), Imported(amount)).Should().BeFalse();

    [Fact]
    public void AreCandidates_InAnotherAccount_IsFalse() =>
        ManualMatching.AreCandidates(Manual(accountId: Guid.CreateVersion7()), Imported()).Should().BeFalse();

    [Fact]
    public void AreCandidates_OfAnotherUser_IsFalse()
    {
        var ofAnotherUser = Transaction.Create(Guid.CreateVersion7(), AccountId, -50m, Day, "Lunch").Value;

        ManualMatching.AreCandidates(ofAnotherUser, Imported()).Should().BeFalse();
    }

    [Fact]
    public void AreCandidates_WithTwoImportedOrTwoManual_IsFalse()
    {
        ManualMatching.AreCandidates(Imported(externalId: "tx-1"), Imported(externalId: "tx-2")).Should().BeFalse();
        ManualMatching.AreCandidates(Manual(), Manual()).Should().BeFalse();
    }

    [Fact]
    public void AreCandidates_WithAnInstallment_IsFalse()
    {
        var installment = InstallmentPurchase.Create(UserId, AccountId, null, 100m, 2, Day, "Phone").Value.Installments[0];

        ManualMatching.AreCandidates(installment, Imported()).Should().BeFalse();
    }

    [Fact]
    public void AreCandidates_WhenTheManualWasKeptWithoutMatch_IsFalse()
    {
        var manual = Manual();
        manual.KeepWithoutMatch(Now);

        ManualMatching.AreCandidates(manual, Imported()).Should().BeFalse();
    }

    [Fact]
    public void AreCandidates_WhenTheImportedWasAlreadyMerged_IsFalse()
    {
        var imported = Imported();
        ManualMatching.Merge(Manual(), imported, Now);

        ManualMatching.AreCandidates(Manual(), imported).Should().BeFalse();
    }

    [Fact]
    public void FindAutomatic_WithASingleCandidateOnEachSide_PairsThem()
    {
        var manual = Manual();
        var imported = Imported(days: 1);

        ManualMatching.FindAutomatic([manual], [imported]).Should().Equal(new MergePair(manual, imported));
    }

    [Fact]
    public void FindAutomatic_WhenTheImportedHasTwoManualCandidates_PairsNothing()
    {
        ManualMatching.FindAutomatic([Manual(), Manual(days: 1)], [Imported()]).Should().BeEmpty();
    }

    [Fact]
    public void FindAutomatic_WhenTheManualHasTwoImportedCandidates_PairsNothing()
    {
        ManualMatching.FindAutomatic([Manual()], [Imported(externalId: "tx-1"), Imported(days: 1, externalId: "tx-2")])
            .Should().BeEmpty();
    }

    [Fact]
    public void FindAutomatic_WithTheSameAmountOnConsecutiveDays_PairsNothing()
    {
        // Two coffees of the same price on the 15th and the 16th, typed and imported: each one has two candidates
        Transaction[] manual = [Manual(-8m), Manual(-8m, days: 1)];
        Transaction[] imported = [Imported(-8m, externalId: "tx-1"), Imported(-8m, days: 1, externalId: "tx-2")];

        ManualMatching.FindAutomatic(manual, imported).Should().BeEmpty();
    }

    [Fact]
    public void FindAutomatic_WithTheSameAmountFarApart_PairsEachOne()
    {
        Transaction[] manual = [Manual(-8m), Manual(-8m, days: 10)];
        Transaction[] imported = [Imported(-8m, externalId: "tx-1"), Imported(-8m, days: 10, externalId: "tx-2")];

        ManualMatching.FindAutomatic(manual, imported).Should().Equal(
            new MergePair(manual[0], imported[0]), new MergePair(manual[1], imported[1]));
    }

    [Fact]
    public void FindGroups_JoinsEveryConnectedTransaction_AndLeavesOutTheLonelyOnes()
    {
        Transaction[] manual = [Manual(-8m), Manual(-8m, days: 1), Manual(-30m, days: 5), Manual(-99m)];
        Transaction[] imported = [Imported(-8m, days: 2, externalId: "tx-1"), Imported(-30m, days: 6, externalId: "tx-2")];

        var groups = ManualMatching.FindGroups(manual, imported);

        groups.Should().HaveCount(2);
        groups.Should().ContainSingle(group => group.Imported.Count == 1 && group.Imported[0] == imported[0])
            .Which.Manual.Should().BeEquivalentTo([manual[0], manual[1]]);
        groups.Should().ContainSingle(group => group.Imported.Count == 1 && group.Imported[0] == imported[1])
            .Which.Manual.Should().Equal(manual[2]);
    }

    [Fact]
    public void FindGroups_FollowsAChainOfCandidates()
    {
        // The 15th matches the 17th, which matches the 19th: one group, though the ends are four days apart
        Transaction[] manual = [Manual(days: 0), Manual(days: 4)];
        Transaction[] imported = [Imported(days: 2)];

        ManualMatching.FindGroups(manual, imported).Should().ContainSingle()
            .Which.Manual.Should().HaveCount(2);
    }

    [Fact]
    public void Merge_KeepsTheCategoryOfTheManualAndMarksTheImported()
    {
        var category = Guid.CreateVersion7();
        var manual = Manual();
        manual.Categorize(category);
        var imported = Imported();

        ManualMatching.Merge(manual, imported, Now).Should().BeNull();

        imported.CategoryId.Should().Be(category);
        imported.MergedAt.Should().Be(Now);
        imported.Amount.Should().Be(-50m);
        imported.Description.Should().Be("RESTAURANT");
    }

    [Fact]
    public void Merge_WhenTheManualHasNoCategory_KeepsTheOneOfTheImported()
    {
        var category = Guid.CreateVersion7();
        var imported = Imported();
        imported.Categorize(category);

        ManualMatching.Merge(Manual(), imported, Now);

        imported.CategoryId.Should().Be(category);
    }

    [Fact]
    public void Merge_OfAPairThatIsNotCandidate_FailsAndChangesNothing()
    {
        var imported = Imported(days: 3);

        ManualMatching.Merge(Manual(), imported, Now).Should().Be(ReviewErrors.InvalidMerge);

        imported.MergedAt.Should().BeNull();
    }

    [Fact]
    public void KeepWithoutMatch_OfAnImportedTransaction_Fails()
    {
        var imported = Imported();

        imported.KeepWithoutMatch(Now).Should().Be(ReviewErrors.NotManual);

        imported.KeptWithoutMatchAt.Should().BeNull();
    }

    [Fact]
    public void KeepWithoutMatch_KeepsTheFirstDate()
    {
        var manual = Manual();

        manual.KeepWithoutMatch(Now).Should().BeNull();
        manual.KeepWithoutMatch(Now.AddDays(1)).Should().BeNull();

        manual.KeptWithoutMatchAt.Should().Be(Now);
    }
}
