using AwesomeAssertions;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Installments;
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
    public void FindOrAddBill_NeverLeavesAMonthWithoutABill()
    {
        var card = CreditCard.Create(UserId, AccountId, 1000m, 25, 5).Value;
        var bills = new List<Bill>();

        card.FindOrAddBill(bills, new(2026, 11, 10)).ClosingDate.Should().Be(new(2026, 11, 25));
        card.FindOrAddBill(bills, new(2027, 2, 1)).ClosingDate.Should().Be(new(2027, 2, 25));
        card.FindOrAddBill(bills, new(2026, 9, 25)).ClosingDate.Should().Be(new(2026, 10, 25));
        card.FindOrAddBill(bills, new(2026, 12, 1)).ClosingDate.Should().Be(new(2026, 12, 25));

        bills.Select(bill => bill.ClosingDate).Order().Should().Equal(
            Enumerable.Range(0, 5).Select(index => new DateOnly(2026, 10, 25).AddMonths(index)));
    }

    [Fact]
    public void FindOrAddBill_AfterTheClosingDayChanged_KeepsTheLongBill()
    {
        var card = CreditCard.Create(UserId, AccountId, 1000m, 25, 5).Value;
        var bills = new List<Bill>();
        card.FindOrAddBill(bills, new(2026, 11, 1));
        card.FindOrAddBill(bills, new(2026, 12, 1));
        card.Update(1000m, 5, 12);
        card.RescheduleOpenBills(bills, Today);

        card.FindOrAddBill(bills, new(2026, 12, 2)).ClosingDate.Should().Be(new(2027, 1, 5));

        bills.Should().HaveCount(2);
    }

    [Fact]
    public void AssignInstallments_PutsOneInEachBill_EvenWhenShortMonthsWouldJoinTwo()
    {
        var card = CreditCard.Create(UserId, AccountId, 1000m, 30, 5).Value;
        var bills = new List<Bill>();
        // The 2nd installment is on 28/02, the closing day of February, so by its date it would go to March,
        // which is where the 3rd one, on 29/03, goes
        var plan = InstallmentPurchase.Create(UserId, AccountId, null, 300m, 3, new(2027, 1, 29), "TV").Value;

        card.AssignInstallments(bills, plan.Installments);

        var closingDates = plan.Installments
            .Select(installment => bills.Single(bill => bill.Id == installment.BillId).ClosingDate);
        closingDates.Should().Equal(new DateOnly(2027, 1, 30), new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 30));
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
