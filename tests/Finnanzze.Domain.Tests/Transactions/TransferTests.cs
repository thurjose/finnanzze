using AwesomeAssertions;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Transactions;

public class TransferTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid BankA = Guid.CreateVersion7();
    private static readonly Guid BankB = Guid.CreateVersion7();

    [Fact]
    public void Create_WithMatchingTransactions_LinksBoth()
    {
        var outgoing = NewTransaction(BankA, -300m);
        var incoming = NewTransaction(BankB, 300m);

        var transfer = Transfer.Create(outgoing, incoming).Value;

        transfer.UserId.Should().Be(UserId);
        transfer.OutgoingTransactionId.Should().Be(outgoing.Id);
        transfer.IncomingTransactionId.Should().Be(incoming.Id);
    }

    [Fact]
    public void Create_InTheSameAccount_Fails()
    {
        Transfer.Create(NewTransaction(BankA, -300m), NewTransaction(BankA, 300m))
            .Error.Should().Be(TransferErrors.SameAccount);
    }

    [Theory]
    [InlineData(-300, 299)]
    [InlineData(300, -300)]
    [InlineData(-300, -300)]
    public void Create_WhenAmountsAreNotOpposite_Fails(int outgoingAmount, int incomingAmount)
    {
        Transfer.Create(NewTransaction(BankA, outgoingAmount), NewTransaction(BankB, incomingAmount))
            .Error.Should().Be(TransferErrors.AmountsDoNotMatch);
    }

    [Fact]
    public void Create_WithTransactionsOfDifferentUsers_Fails()
    {
        var fromAnotherUser = Transaction.Create(Guid.CreateVersion7(), BankB, 300m, new(2026, 12, 2), "Pix").Value;

        Transfer.Create(NewTransaction(BankA, -300m), fromAnotherUser)
            .Error.Should().Be(TransferErrors.DifferentUsers);
    }

    private static Transaction NewTransaction(Guid accountId, decimal amount) =>
        Transaction.Create(UserId, accountId, amount, new(2026, 12, 2), "Pix").Value;
}
