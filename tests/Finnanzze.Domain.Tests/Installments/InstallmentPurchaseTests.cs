using AwesomeAssertions;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Installments;

public class InstallmentPurchaseTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();

    [Fact]
    public void Create_MakesOneExpensePerMonth_ThatAddUpToTheTotal()
    {
        var plan = InstallmentPurchase.Create(UserId, AccountId, null, 1000m, 3, new(2026, 1, 31), " Notebook ").Value;

        plan.Purchase.Should().BeEquivalentTo(new { Description = "Notebook", Total = 1000m, Count = 3 });
        plan.Installments.Select(item => item.Amount).Should().Equal(-333.34m, -333.33m, -333.33m);
        plan.Installments.Select(item => item.Date).Should().Equal(
            new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31));
        plan.Installments.Select(item => item.InstallmentNumber).Should().Equal(1, 2, 3);
        plan.Installments.Should().OnlyContain(item => item.InstallmentPurchaseId == plan.Purchase.Id);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(73)]
    public void Create_OutsideTheAllowedCount_Fails(int count)
    {
        InstallmentPurchase.Create(UserId, AccountId, null, 1000m, count, new(2026, 1, 1), "Notebook")
            .Error.Should().Be(InstallmentErrors.InvalidCount);
    }

    [Fact]
    public void KeepOnly_AdjustsTheTotalAndTheCount()
    {
        var plan = InstallmentPurchase.Create(UserId, AccountId, null, 1000m, 3, new(2026, 1, 1), "Notebook").Value;

        plan.Purchase.KeepOnly([.. plan.Installments.Take(2)]);

        plan.Purchase.Should().BeEquivalentTo(new { Total = 666.67m, Count = 2 });
    }

    [Fact]
    public void Installment_CannotChangeAmountOrDate_ButCanChangeTheDescription()
    {
        var installment = InstallmentPurchase.Create(UserId, AccountId, null, 100m, 2, new(2026, 1, 1), "Shoes").Value.Installments[0];

        installment.Update(-1m, installment.Date, "Shoes").Should().Be(TransactionErrors.InInstallments);
        installment.Update(installment.Amount, new(2026, 1, 2), "Shoes").Should().Be(TransactionErrors.InInstallments);
        installment.Update(installment.Amount, installment.Date, "Boots").Should().BeNull();
    }
}
