using AwesomeAssertions;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Sync;

public class ReconciliationTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();
    private static readonly DateOnly Day = new(2026, 12, 20);

    private static ExternalAccount Account(string externalId, AccountType type, string number, string currency = "BRL") =>
        ExternalAccount.Create(UserId, Guid.CreateVersion7(), externalId, "Conta", type, number, currency, 0m);

    private static Transaction Imported(string externalId, decimal amount = -50m, string description = "COMPRA") =>
        Transaction.CreateImported(
            UserId, AccountId, new ImportedData(externalId, amount, Day, description, false, null, false, null)).Value;

    [Fact]
    public void PreviousAccount_FindsTheOldAccountWithTheSameKindCurrencyAndNumber()
    {
        var checking = Account("old-1", AccountType.Checking, "0001/12345-6");
        var card = Account("old-2", AccountType.CreditCard, "4395");

        Reconciliation.PreviousAccount([checking, card], AccountType.Checking, "BRL", "45-6").Should().BeSameAs(checking);
    }

    [Fact]
    public void PreviousAccount_AssumesNothingWithTwoPossibleAnswers()
    {
        var first = Account("old-1", AccountType.Savings, "0000");
        var second = Account("old-2", AccountType.Savings, "0000");

        Reconciliation.PreviousAccount([first, second], AccountType.Savings, "BRL", "0000").Should().BeNull();
    }

    [Fact]
    public void PreviousAccount_NeedsTheSameCurrency() =>
        Reconciliation.PreviousAccount([Account("old-1", AccountType.Checking, "1234", "USD")], AccountType.Checking, "BRL", "1234")
            .Should().BeNull();

    [Fact]
    public void PreviousTransaction_FindsTheOldIdThatThisImportDidNotBring()
    {
        var old = Imported("old-tx");

        Reconciliation.PreviousTransaction([old], new HashSet<string> { "new-tx" }, -50m, Day, "COMPRA").Should().BeSameAs(old);
    }

    [Fact]
    public void PreviousTransaction_IgnoresATransactionThatThisImportAlsoBrought()
    {
        // Two equal coffees on the same day are two transactions, not a renewal
        var first = Imported("tx-1");

        Reconciliation.PreviousTransaction([first], new HashSet<string> { "tx-1", "tx-2" }, -50m, Day, "COMPRA").Should().BeNull();
    }

    [Theory]
    [InlineData(-51, "COMPRA")]
    [InlineData(-50, "OUTRA")]
    public void PreviousTransaction_NeedsTheSameAmountAndDescription(decimal amount, string description) =>
        Reconciliation.PreviousTransaction([Imported("old-tx")], new HashSet<string>(), amount, Day, description).Should().BeNull();

    [Fact]
    public void PreviousTransaction_GivesEachOfTwoEqualNewOnesItsOwnOldRow()
    {
        var known = new List<Finnanzze.Domain.Transactions.Transaction> { Imported("old-1"), Imported("old-2") };
        var idsInThisImport = new HashSet<string> { "new-1", "new-2" };

        var first = Reconciliation.PreviousTransaction(known, idsInThisImport, -50m, Day, "COMPRA")!;
        first.ReplaceExternalId("new-1");
        var second = Reconciliation.PreviousTransaction(known, idsInThisImport, -50m, Day, "COMPRA")!;
        second.ReplaceExternalId("new-2");

        new[] { first, second }.Should().OnlyHaveUniqueItems();
        Reconciliation.PreviousTransaction(known, new HashSet<string> { "new-1", "new-2", "new-3" }, -50m, Day, "COMPRA")
            .Should().BeNull("a third equal transaction is a new one");
    }
}
