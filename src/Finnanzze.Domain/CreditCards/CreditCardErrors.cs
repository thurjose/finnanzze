using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.CreditCards;

public static class CreditCardErrors
{
    public static readonly DomainError NotFound = new("credit_card.not_found", DomainErrorKind.NotFound);
    public static readonly DomainError NotACreditCard = new("credit_card.not_a_credit_card", DomainErrorKind.Conflict);
    public static readonly DomainError InvalidLimit = new("credit_card.invalid_limit");
    public static readonly DomainError InvalidClosingDay = new("credit_card.invalid_closing_day");
    public static readonly DomainError InvalidDueDay = new("credit_card.invalid_due_day");
    public static readonly DomainError BillNotFound = new("bill.not_found", DomainErrorKind.NotFound);
}
