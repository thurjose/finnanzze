using AwesomeAssertions;
using Finnanzze.Domain.CreditCards;
using Xunit;

namespace Finnanzze.Domain.Tests.CreditCards;

public class CreditCardTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();
    private static readonly DateOnly Today = new(2026, 12, 10);

    [Theory]
    [InlineData(0, 25, 5)]
    [InlineData(1000, 0, 5)]
    [InlineData(1000, 25, 32)]
    [InlineData(1000, 25, 25)]
    public void Create_WithInvalidData_Fails(int limit, int closingDay, int dueDay)
    {
        CreditCard.Create(UserId, AccountId, limit, closingDay, dueDay).IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void RescheduleOpenBills_MovesOnlyTheBillsThatDidNotClose_InOrder()
    {
        var card = CreditCard.Create(UserId, AccountId, 1000m, 25, 5).Value;
        var bills = Enumerable.Range(0, 3)
            .Select(index => card.NewBill(new DateOnly(2026, 11, 25).AddMonths(index)))
            .ToArray();

        card.Update(2000m, 5, 12).Should().BeNull();
        card.RescheduleOpenBills(bills, Today);

        bills.Select(bill => bill.ClosingDate).Should().Equal(
            new DateOnly(2026, 11, 25), new DateOnly(2027, 1, 5), new DateOnly(2027, 2, 5));
        bills.Select(bill => bill.DueDate).Should().Equal(
            new DateOnly(2026, 12, 5), new DateOnly(2027, 1, 12), new DateOnly(2027, 2, 12));
    }
}
