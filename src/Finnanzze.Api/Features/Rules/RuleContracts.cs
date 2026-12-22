using Finnanzze.Domain.Rules;

namespace Finnanzze.Api.Features.Rules;

public sealed record CategoryRuleResponse(
    Guid Id,
    Guid CategoryId,
    int Position,
    string? DescriptionContains,
    string? DescriptionStartsWith,
    string? CounterpartDocument,
    Guid? AccountId,
    RuleDirection? Direction,
    decimal? MinAmount,
    decimal? MaxAmount);

/// <summary>Every condition left empty is ignored; at least one must be set. Amounts are absolute values.</summary>
public sealed record SaveCategoryRuleRequest(
    Guid CategoryId,
    string? DescriptionContains = null,
    string? DescriptionStartsWith = null,
    string? CounterpartDocument = null,
    Guid? AccountId = null,
    RuleDirection? Direction = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null);

/// <param name="Rule">The rule as saved.</param>
/// <param name="Categorized">Transactions without a category that the rule categorized right away (D-114).</param>
public sealed record SavedCategoryRuleResponse(CategoryRuleResponse Rule, int Categorized);

/// <param name="Ids">Every rule of the user, in the new order.</param>
public sealed record ReorderRulesRequest(IReadOnlyList<Guid> Ids);

/// <summary>One category of Pluggy and the category of the user it becomes (D-064).</summary>
/// <param name="PluggyCategoryId">The id at Pluggy, such as 05010000.</param>
/// <param name="NamePortuguese">Pluggy's descriptionTranslated.</param>
/// <param name="NameEnglish">Pluggy's description.</param>
/// <param name="ParentId">The id of the parent category at Pluggy, for grouping.</param>
/// <param name="CategoryId">The category of the user, or null to send the transactions to the review.</param>
/// <param name="IsSuggestion">True while the user has not changed it and the app's suggestion applies.</param>
public sealed record CategoryMappingResponse(
    string PluggyCategoryId,
    string NamePortuguese,
    string NameEnglish,
    string? ParentId,
    Guid? CategoryId,
    bool IsSuggestion);

public sealed record UpdateCategoryMappingRequest(Guid? CategoryId);
