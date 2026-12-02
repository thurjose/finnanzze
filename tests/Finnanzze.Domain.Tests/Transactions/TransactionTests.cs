using AwesomeAssertions;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Transactions;

public class TransactionTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();
    private static readonly DateOnly Today = new(2026, 12, 2);

    [Fact]
    public void Create_WithValidData_KeepsTheSignedAmount()
    {
        var transaction = Transaction.Create(UserId, AccountId, -48.90m, Today, " iFood ").Value;

        transaction.AccountId.Should().Be(AccountId);
        transaction.Amount.Should().Be(-48.90m);
        transaction.Date.Should().Be(Today);
        transaction.Description.Should().Be("iFood");
        transaction.CategoryId.Should().BeNull();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("10.005")]
    public void Create_WithInvalidAmount_Fails(string amountText)
    {
        var amount = decimal.Parse(amountText, System.Globalization.CultureInfo.InvariantCulture);

        Transaction.Create(UserId, AccountId, amount, Today, "iFood").Error.Should().Be(TransactionErrors.InvalidAmount);
    }

    [Fact]
    public void Create_WithoutDescription_Fails()
    {
        Transaction.Create(UserId, AccountId, 10m, Today, " ").Error.Should().Be(TransactionErrors.InvalidDescription);
    }

    [Fact]
    public void Update_ChangesTheData_OnlyWhenItIsValid()
    {
        var transaction = Transaction.Create(UserId, AccountId, 10m, Today, "Pix").Value;

        transaction.Update(0m, Today, "Other").Should().Be(TransactionErrors.InvalidAmount);
        transaction.Description.Should().Be("Pix");

        transaction.Update(-20m, Today.AddDays(-1), " Market ").Should().BeNull();
        (transaction.Amount, transaction.Date, transaction.Description)
            .Should().Be((-20m, Today.AddDays(-1), "Market"));
    }

    [Fact]
    public void Categorize_ChangesTheCategory()
    {
        var categoryId = Guid.CreateVersion7();
        var transaction = Transaction.Create(UserId, AccountId, 10m, Today, "Pix").Value;

        transaction.Categorize(categoryId);

        transaction.CategoryId.Should().Be(categoryId);
    }
}
