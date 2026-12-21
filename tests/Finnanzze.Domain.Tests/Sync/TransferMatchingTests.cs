using AwesomeAssertions;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Sync;

public class TransferMatchingTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid Inter = Guid.CreateVersion7();
    private static readonly Guid Bradesco = Guid.CreateVersion7();
    private static readonly Guid Wise = Guid.CreateVersion7();
    private static readonly DateOnly Day = new(2026, 12, 15);

    private static TransferCandidate Imported(Guid accountId, decimal amount, int days = 0, string currency = "BRL") =>
        new(Transaction.CreateImported(UserId, accountId, new ImportedData(
            $"tx-{Guid.CreateVersion7()}", amount, Day.AddDays(days), "PIX", false, null, false, null)).Value, currency);

    private static TransferCandidate Manual(Guid accountId, decimal amount, int days = 0) =>
        new(Transaction.Create(UserId, accountId, amount, Day.AddDays(days), "Pix").Value, "BRL");

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-3)]
    public void IsPair_WithOppositeAmountsUpToThreeDaysApart_IsTrue(int days) =>
        TransferMatching.IsPair(Imported(Inter, -300m), Imported(Bradesco, 300m, days)).Should().BeTrue();

    [Theory]
    [InlineData(4)]
    [InlineData(-4)]
    public void IsPair_FourDaysApart_IsFalse(int days) =>
        TransferMatching.IsPair(Imported(Inter, -300m), Imported(Bradesco, 300m, days)).Should().BeFalse();

    [Theory]
    [InlineData(-300, -300)]
    [InlineData(300, -300)]
    [InlineData(-300, 300.01)]
    public void IsPair_WhenTheAmountsAreNotOpposite_IsFalse(decimal outgoing, decimal incoming) =>
        TransferMatching.IsPair(Imported(Inter, outgoing), Imported(Bradesco, incoming)).Should().BeFalse();

    [Fact]
    public void IsPair_WithAnInstallment_IsFalse()
    {
        var plan = Finnanzze.Domain.Installments.InstallmentPurchase.Create(UserId, Bradesco, null, 600m, 2, Day, "Phone").Value;

        TransferMatching.IsPair(Imported(Inter, -300m), new TransferCandidate(plan.Installments[0], "BRL")).Should().BeFalse();
    }

    [Fact]
    public void IsPair_InTheSameAccount_IsFalse() =>
        TransferMatching.IsPair(Imported(Inter, -300m), Imported(Inter, 300m)).Should().BeFalse();

    [Fact]
    public void IsPair_InAccountsOfOtherCurrencies_IsFalse() =>
        TransferMatching.IsPair(Imported(Inter, -300m), Imported(Wise, 300m, currency: "USD")).Should().BeFalse();

    [Fact]
    public void IsPair_WithTwoManualTransactions_IsFalse() =>
        TransferMatching.IsPair(Manual(Inter, -300m), Manual(Bradesco, 300m)).Should().BeFalse();

    [Fact]
    public void IsPair_WithOneImportedSide_IsTrue()
    {
        TransferMatching.IsPair(Manual(Inter, -300m), Imported(Bradesco, 300m)).Should().BeTrue();
        TransferMatching.IsPair(Imported(Inter, -300m), Manual(Bradesco, 300m)).Should().BeTrue();
    }

    [Fact]
    public void IsPair_OfDifferentUsers_IsFalse()
    {
        var ofAnotherUser = new TransferCandidate(
            Transaction.Create(Guid.CreateVersion7(), Bradesco, 300m, Day, "Pix").Value, "BRL");

        TransferMatching.IsPair(Imported(Inter, -300m), ofAnotherUser).Should().BeFalse();
    }

    [Fact]
    public void FindPairs_ListsEveryPossiblePair()
    {
        // One Pix out and two Pix in of the same amount: both pairs show, for the user to choose (D-066)
        var outgoing = Imported(Inter, -300m);
        var first = Imported(Bradesco, 300m, 1);
        var second = Imported(Wise, 300m, 2);

        TransferMatching.FindPairs([outgoing, first, second, Imported(Bradesco, 50m)], new HashSet<(Guid, Guid)>())
            .Should().BeEquivalentTo([
                new TransferPair(outgoing.Transaction, first.Transaction),
                new TransferPair(outgoing.Transaction, second.Transaction),
            ]);
    }

    [Fact]
    public void FindPairs_LeavesOutTheDismissedPairs()
    {
        var outgoing = Imported(Inter, -300m);
        var first = Imported(Bradesco, 300m);
        var second = Imported(Wise, 300m);
        var dismissed = new HashSet<(Guid, Guid)> { (outgoing.Transaction.Id, first.Transaction.Id) };

        TransferMatching.FindPairs([outgoing, first, second], dismissed)
            .Should().Equal(new TransferPair(outgoing.Transaction, second.Transaction));
    }
}
