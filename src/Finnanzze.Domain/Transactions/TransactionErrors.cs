using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Transactions;

public static class TransactionErrors
{
    public static readonly DomainError NotFound = new("transaction.not_found", DomainErrorKind.NotFound);
    public static readonly DomainError InTransfer = new("transaction.in_transfer", DomainErrorKind.Conflict);
    public static readonly DomainError InInstallments = new("transaction.in_installments", DomainErrorKind.Conflict);
    public static readonly DomainError UnknownAccount = new("transaction.unknown_account");
    public static readonly DomainError UnknownCategory = new("transaction.unknown_category");
    public static readonly DomainError InvalidAmount = new("transaction.invalid_amount");
    public static readonly DomainError InvalidDate = new("transaction.invalid_date");
    public static readonly DomainError InvalidDescription = new("transaction.invalid_description");
}
