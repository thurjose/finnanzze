using AwesomeAssertions;
using Finnanzze.Domain.Accounts;
using Xunit;

namespace Finnanzze.Domain.Tests.Accounts;

public class AccountTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Create_WithValidData_NormalizesNameAndCurrency()
    {
        var account = Account.Create(UserId, "  Wallet ", AccountType.Cash, "brl", 150m).Value;

        account.Id.Should().NotBeEmpty();
        account.UserId.Should().Be(UserId);
        account.Name.Should().Be("Wallet");
        account.Type.Should().Be(AccountType.Cash);
        account.CurrencyCode.Should().Be("BRL");
        account.OpeningBalance.Should().Be(150m);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutName_Fails(string name)
    {
        var result = Account.Create(UserId, name, AccountType.Checking, "BRL", 0m);

        result.Error.Should().Be(AccountErrors.InvalidName);
    }

    [Fact]
    public void Create_WithNameLongerThanTheLimit_Fails()
    {
        var name = new string('a', Account.NameMaxLength + 1);

        Account.Create(UserId, name, AccountType.Checking, "BRL", 0m).Error.Should().Be(AccountErrors.InvalidName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("R$")]
    [InlineData("REAL")]
    [InlineData("B1L")]
    public void Create_WithMalformedCurrency_Fails(string currencyCode)
    {
        var result = Account.Create(UserId, "Bank", AccountType.Checking, currencyCode, 0m);

        result.Error.Should().Be(AccountErrors.InvalidCurrency);
    }

    [Fact]
    public void Create_WithFractionsOfACent_Fails()
    {
        var result = Account.Create(UserId, "Bank", AccountType.Checking, "BRL", 0.001m);

        result.Error.Should().Be(AccountErrors.InvalidOpeningBalance);
    }
}
