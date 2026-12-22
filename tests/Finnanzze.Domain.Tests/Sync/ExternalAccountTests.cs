using AwesomeAssertions;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Sync;
using Xunit;

namespace Finnanzze.Domain.Tests.Sync;

public class ExternalAccountTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    private static ExternalAccount Create(string currency = "BRL") =>
        ExternalAccount.Create(UserId, Guid.CreateVersion7(), "acc-1", "Conta Corrente", AccountType.Checking, "0001/123456-7", currency, 10m);

    [Fact]
    public void Create_StartsPendingAndKeepsOnlyTheEndOfTheNumber()
    {
        var account = Create();

        account.Choice.Should().Be(ExternalAccountChoice.Pending);
        account.AccountId.Should().BeNull();
        account.NumberEnd.Should().Be("56-7");
    }

    [Theory]
    [InlineData("BANK", "CHECKING_ACCOUNT", AccountType.Checking)]
    [InlineData("BANK", "SAVINGS_ACCOUNT", AccountType.Savings)]
    [InlineData("CREDIT", "CREDIT_CARD", AccountType.CreditCard)]
    public void TypeFor_MapsPluggysTypes(string type, string subtype, AccountType expected) =>
        ExternalAccount.TypeFor(type, subtype).Should().Be(expected);

    [Fact]
    public void LinkTo_AnAccountOfTheSameCurrency()
    {
        var external = Create();
        var account = Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 0m).Value;

        external.LinkTo(account).Should().BeNull();

        external.Choice.Should().Be(ExternalAccountChoice.Linked);
        external.AccountId.Should().Be(account.Id);
    }

    [Fact]
    public void LinkTo_RejectsAnotherCurrency()
    {
        var external = Create("USD");
        var account = Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 0m).Value;

        external.LinkTo(account).Should().Be(SyncErrors.CurrencyDoesNotMatch);
        external.Choice.Should().Be(ExternalAccountChoice.Pending);
    }

    [Fact]
    public void Ignore_DropsTheLink()
    {
        var external = Create();
        external.LinkTo(Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 0m).Value);

        external.Ignore();

        external.Choice.Should().Be(ExternalAccountChoice.Ignored);
        external.AccountId.Should().BeNull();
    }

    [Fact]
    public void Unlink_WaitsForANewChoice_AndForgetsWhatWasImported()
    {
        var external = Create();
        external.LinkTo(Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 0m).Value);
        external.MarkImported(new DateOnly(2026, 12, 21));

        external.Unlink();

        external.Should().BeEquivalentTo(new
        {
            Choice = ExternalAccountChoice.Pending,
            AccountId = (Guid?)null,
            LastImportedOn = (DateOnly?)null,
        });
    }

    [Fact]
    public void ImportFrom_ReadsTheWholeHistoryFirstAndThenTheLast30Days()
    {
        var external = Create();
        var historyFrom = new DateOnly(2025, 12, 22);

        external.ImportFrom(historyFrom).Should().Be(historyFrom);

        external.MarkImported(new DateOnly(2026, 12, 22));
        external.ImportFrom(historyFrom).Should().Be(new DateOnly(2026, 11, 22));
    }

    [Fact]
    public void ImportFrom_NeverGoesBeforeTheHistory()
    {
        var external = Create();
        external.MarkImported(new DateOnly(2026, 1, 10));

        external.ImportFrom(new DateOnly(2026, 1, 1)).Should().Be(new DateOnly(2026, 1, 1));
    }
}
