using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Rules;

/// <summary>Whether a rule looks at money coming in or going out; null in the rule means both.</summary>
public enum RuleDirection
{
    Income = 1,
    Expense = 2,
}

/// <summary>
/// Gives a category to a transaction that arrives from Pluggy (D-065, D-113). Every condition that is set must
/// match at the same time, and the first rule in the list that matches wins, before the Pluggy category.
/// </summary>
public sealed class CategoryRule : Entity
{
    public const int TextMaxLength = 100;
    public const int DocumentMaxLength = 14;

    // Used by EF Core when it loads a rule from the database
    private CategoryRule()
    {
    }

    public Guid CategoryId { get; private set; }

    /// <summary>Place in the list, from 0; the lowest that matches wins.</summary>
    public int Position { get; private set; }

    /// <summary>A piece of the description, compared without case or accents.</summary>
    public string? DescriptionContains { get; private set; }

    public string? DescriptionStartsWith { get; private set; }

    /// <summary>CPF or CNPJ of the other party, only digits.</summary>
    public string? CounterpartDocument { get; private set; }

    public Guid? AccountId { get; private set; }

    public RuleDirection? Direction { get; private set; }

    /// <summary>Lowest absolute amount, inclusive.</summary>
    public decimal? MinAmount { get; private set; }

    /// <summary>Highest absolute amount, inclusive.</summary>
    public decimal? MaxAmount { get; private set; }

    public static Result<CategoryRule> Create(Guid userId, int position, CategoryRuleData data)
    {
        var rule = new CategoryRule { UserId = userId, Position = position };
        return rule.Update(data) is { } error ? Result.Failure<CategoryRule>(error) : Result.Success(rule);
    }

    /// <returns>The error that kept the rule unchanged, or null when it was updated.</returns>
    public DomainError? Update(CategoryRuleData data)
    {
        var contains = Clean(data.DescriptionContains);
        var startsWith = Clean(data.DescriptionStartsWith);
        if (contains?.Length > TextMaxLength || startsWith?.Length > TextMaxLength)
        {
            return RuleErrors.InvalidText;
        }

        var document = Clean(data.CounterpartDocument) is { } typed ? new string([.. typed.Where(char.IsDigit)]) : null;
        if (document is not null && document.Length is not (11 or DocumentMaxLength))
        {
            return RuleErrors.InvalidDocument;
        }

        if (data.MinAmount < 0 || data.MaxAmount < 0 || data.MinAmount > data.MaxAmount)
        {
            return RuleErrors.InvalidAmountRange;
        }

        if (contains is null && startsWith is null && document is null && data.AccountId is null
            && data.Direction is null && data.MinAmount is null && data.MaxAmount is null)
        {
            return RuleErrors.NoCondition;
        }

        CategoryId = data.CategoryId;
        DescriptionContains = contains;
        DescriptionStartsWith = startsWith;
        CounterpartDocument = document;
        AccountId = data.AccountId;
        Direction = data.Direction;
        MinAmount = data.MinAmount;
        MaxAmount = data.MaxAmount;
        return null;
    }

    public void MoveTo(int position) => Position = position;

    /// <summary>Whether every condition that is set matches the transaction (D-113); the others are ignored.</summary>
    public bool Matches(RuleSubject subject)
    {
        var absolute = Math.Abs(subject.Amount);

        return (AccountId is null || AccountId == subject.AccountId)
            && Direction switch
            {
                RuleDirection.Income => subject.Amount > 0,
                RuleDirection.Expense => subject.Amount < 0,
                _ => true,
            }
            && (MinAmount is null || absolute >= MinAmount)
            && (MaxAmount is null || absolute <= MaxAmount)
            && (CounterpartDocument is null || CounterpartDocument == subject.DocumentDigits)
            && (DescriptionStartsWith is null
                || subject.NormalizedDescription.StartsWith(RuleText.Normalize(DescriptionStartsWith), StringComparison.Ordinal))
            && (DescriptionContains is null
                || subject.NormalizedDescription.Contains(RuleText.Normalize(DescriptionContains), StringComparison.Ordinal));
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

public sealed record CategoryRuleData(
    Guid CategoryId,
    string? DescriptionContains,
    string? DescriptionStartsWith,
    string? CounterpartDocument,
    Guid? AccountId,
    RuleDirection? Direction,
    decimal? MinAmount,
    decimal? MaxAmount);
