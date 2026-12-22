using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Rules;

public static class RuleErrors
{
    public static readonly DomainError NotFound = new("rule.not_found", DomainErrorKind.NotFound);
    public static readonly DomainError NoCondition = new("rule.no_condition");
    public static readonly DomainError InvalidText = new("rule.invalid_text");
    public static readonly DomainError InvalidDocument = new("rule.invalid_document");
    public static readonly DomainError InvalidAmountRange = new("rule.invalid_amount_range");
    public static readonly DomainError CategoryNotFound = new("rule.category_not_found", DomainErrorKind.NotFound);
    public static readonly DomainError AccountNotFound = new("rule.account_not_found", DomainErrorKind.NotFound);
    public static readonly DomainError InvalidOrder = new("rule.invalid_order");
    public static readonly DomainError MappingNotFound = new("rule.mapping_not_found", DomainErrorKind.NotFound);
}
