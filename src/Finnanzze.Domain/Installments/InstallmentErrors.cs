using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Installments;

public static class InstallmentErrors
{
    public static readonly DomainError NotFound = new("installments.not_found", DomainErrorKind.NotFound);
    public static readonly DomainError InvalidCount = new("installments.invalid_count");
    public static readonly DomainError InvalidTotal = new("installments.invalid_total");
    public static readonly DomainError TotalTooSmall = new("installments.total_too_small");
}
