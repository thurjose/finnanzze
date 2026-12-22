using AwesomeAssertions;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Sync;

public class ImportedTransactionTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();

    private static ImportedData Data(decimal amount = -50m, bool isPending = false, string description = "COMPRA") =>
        new("tx-1", amount, new DateOnly(2026, 12, 20), description, isPending, "11111111000111", false, "08010000");

    [Fact]
    public void CreateImported_KeepsTheDataOfPluggy()
    {
        var transaction = Transaction.CreateImported(UserId, AccountId, Data()).Value;

        transaction.ExternalId.Should().Be("tx-1");
        transaction.Amount.Should().Be(-50m);
        transaction.CounterpartDocument.Should().Be("11111111000111");
        transaction.ExternalCategoryId.Should().Be("08010000");
        transaction.CategoryId.Should().BeNull();
    }

    [Fact]
    public void CreateImported_RejectsAZeroAmount() =>
        Transaction.CreateImported(UserId, AccountId, Data(amount: 0)).Error.Should().Be(TransactionErrors.InvalidAmount);

    [Fact]
    public void RefreshImported_UpdatesAPendingTransaction()
    {
        var transaction = Transaction.CreateImported(UserId, AccountId, Data(isPending: true)).Value;

        transaction.RefreshImported(Data(amount: -52.3m, description: "COMPRA FINAL")).Should().BeTrue();

        transaction.Amount.Should().Be(-52.3m);
        transaction.Description.Should().Be("COMPRA FINAL");
        transaction.IsPending.Should().BeFalse();
    }

    [Fact]
    public void RefreshImported_LeavesASettledTransactionAsTheUserLeftIt()
    {
        var transaction = Transaction.CreateImported(UserId, AccountId, Data()).Value;
        transaction.Update(-50m, transaction.Date, "Mercado");

        transaction.RefreshImported(Data(description: "COMPRA")).Should().BeFalse();

        transaction.Description.Should().Be("Mercado");
    }
}
