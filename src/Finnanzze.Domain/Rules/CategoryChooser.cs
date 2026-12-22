using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Transactions;

namespace Finnanzze.Domain.Rules;

/// <summary>The category a Pluggy category becomes for the user.</summary>
/// <param name="CategoryId">Null sends the transaction to the review.</param>
/// <param name="ChosenByUser">True when the user mapped this exact Pluggy category; false for a suggestion or a parent's mapping.</param>
public readonly record struct MappingChoice(Guid? CategoryId, bool ChosenByUser);

/// <summary>
/// Turns a Pluggy category into a category of the user (D-064): the user's mapping first, then the app's
/// suggestion, and when neither exists for the exact category, the same for its parent, up the tree.
/// </summary>
public sealed class CategoryMappingResolver
{
    // Pluggy's tree has 3 levels; the limit only guards against a loop in what Pluggy sends
    private const int MaxDepth = 8;

    private readonly Dictionary<string, PluggyCategoryNode> _catalogue;
    private readonly Dictionary<string, Guid?> _mappings;
    private readonly HashSet<Guid> _categories;
    private readonly Dictionary<string, Guid> _categoriesByIcon;

    /// <param name="catalogue">Pluggy's categories, which give the parents and the names the suggestions use.</param>
    /// <param name="mappings">The user's mappings.</param>
    /// <param name="categories">The user's categories that still exist, oldest first, so a suggestion takes the default category.</param>
    public CategoryMappingResolver(
        IEnumerable<PluggyCategoryNode> catalogue, IEnumerable<CategoryMapping> mappings, IEnumerable<Category> categories)
    {
        _catalogue = catalogue.DistinctBy(node => node.Id).ToDictionary(node => node.Id, StringComparer.Ordinal);
        _mappings = mappings.DistinctBy(mapping => mapping.PluggyCategoryId)
            .ToDictionary(mapping => mapping.PluggyCategoryId, mapping => mapping.CategoryId, StringComparer.Ordinal);

        var list = categories.ToList();
        _categories = [.. list.Select(category => category.Id)];
        _categoriesByIcon = list.DistinctBy(category => category.Icon)
            .ToDictionary(category => category.Icon, category => category.Id, StringComparer.Ordinal);
    }

    public bool CategoryExists(Guid categoryId) => _categories.Contains(categoryId);

    public MappingChoice Resolve(string pluggyCategoryId)
    {
        string? id = pluggyCategoryId;

        for (var depth = 0; id is not null && depth < MaxDepth; depth++)
        {
            // A mapping without a category, or to a category deleted since, sends to the review and stops here
            if (_mappings.TryGetValue(id, out var mapped))
            {
                return new MappingChoice(mapped is { } chosen && CategoryExists(chosen) ? chosen : null, ChosenByUser: depth == 0);
            }

            if (!_catalogue.TryGetValue(id, out var node))
            {
                break;
            }

            if (PluggyCategorySuggestions.IconFor(node) is { } icon && _categoriesByIcon.TryGetValue(icon, out var suggested))
            {
                return new MappingChoice(suggested, ChosenByUser: false);
            }

            id = node.IsTopLevel ? null : node.ParentId;
        }

        return new MappingChoice(null, ChosenByUser: false);
    }
}

/// <summary>
/// Picks the category of an imported transaction (D-007, D-113): the first rule that matches, else the mapping
/// of its Pluggy category, else none, which sends it to the review.
/// </summary>
public sealed class CategoryChooser
{
    private readonly RuleSet _rules;
    private readonly CategoryMappingResolver _mappings;

    private CategoryChooser(RuleSet rules, CategoryMappingResolver mappings)
    {
        _rules = rules;
        _mappings = mappings;
    }

    /// <param name="rules">The user's rules, in any order.</param>
    /// <param name="mappings">The user's mappings of Pluggy categories.</param>
    /// <param name="catalogue">Pluggy's categories; empty when they could not be read, which leaves only the rules and the user's mappings of exact categories.</param>
    /// <param name="categories">The user's categories that still exist, oldest first.</param>
    public static CategoryChooser Create(
        IEnumerable<CategoryRule> rules,
        IEnumerable<CategoryMapping> mappings,
        IEnumerable<PluggyCategoryNode> catalogue,
        IEnumerable<Category> categories)
    {
        var resolver = new CategoryMappingResolver(catalogue, mappings, categories);

        // A rule whose category was deleted since would give a category that no longer exists
        return new CategoryChooser(new RuleSet(rules.Where(rule => resolver.CategoryExists(rule.CategoryId))), resolver);
    }

    /// <returns>The category to give, or null to leave the transaction for the review.</returns>
    public Guid? For(Transaction transaction) =>
        _rules.FirstMatch(RuleSubject.From(transaction))?.CategoryId
        ?? (transaction.ExternalCategoryId is { } pluggyCategoryId ? _mappings.Resolve(pluggyCategoryId).CategoryId : null);
}
