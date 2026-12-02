using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Transactions;

public static class TransactionErrors
{
    public static readonly DomainError InvalidAmount = new("transaction.invalid_amount");
    public static readonly DomainError InvalidDescription = new("transaction.invalid_description");
}
