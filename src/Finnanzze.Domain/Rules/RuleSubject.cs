using Finnanzze.Domain.Transactions;

namespace Finnanzze.Domain.Rules;

/// <summary>What a rule looks at in a transaction.</summary>
/// <param name="AccountId">The account of the transaction.</param>
/// <param name="Amount">Positive when money comes in, negative when it goes out.</param>
/// <param name="Description">The description as the bank sent it.</param>
/// <param name="CounterpartDocument">CPF or CNPJ of the other party, when the bank sends it.</param>
public sealed record RuleSubject(Guid AccountId, decimal Amount, string Description, string? CounterpartDocument)
{
    /// <summary>Worked out once, since every rule of the list compares against it.</summary>
    internal string NormalizedDescription { get; } = RuleText.Normalize(Description);

    internal string? DocumentDigits { get; } =
        CounterpartDocument is null ? null : new string([.. CounterpartDocument.Where(char.IsDigit)]);

    public static RuleSubject From(Transaction transaction) =>
        new(transaction.AccountId, transaction.Amount, transaction.Description, transaction.CounterpartDocument);
}

/// <summary>The rules of a user in their order: the first that matches gives the category (D-113).</summary>
public sealed class RuleSet(IEnumerable<CategoryRule> rules)
{
    // A stable sort, so two rules with the same position keep the order they came in
    private readonly CategoryRule[] _rules = [.. rules.OrderBy(rule => rule.Position)];

    public CategoryRule? FirstMatch(RuleSubject subject) => _rules.FirstOrDefault(rule => rule.Matches(subject));
}
