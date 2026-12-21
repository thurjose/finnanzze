namespace Finnanzze.Domain.Rules;

/// <summary>A category of Pluggy's tree, with only what the mapping needs.</summary>
/// <param name="Id">Such as 05000000.</param>
/// <param name="Description">Pluggy's name in English, such as Transfers.</param>
/// <param name="ParentId">The category one level up, or null at the top of the tree.</param>
public sealed record PluggyCategoryNode(string Id, string Description, string? ParentId)
{
    public bool IsTopLevel => string.IsNullOrEmpty(ParentId);
}

/// <summary>
/// The default category the app suggests for a Pluggy category until the user changes it (D-064). Only the
/// top-level categories that clearly match a default category are here; their children follow them, and the rest
/// go to the review.
/// </summary>
/// <remarks>
/// The table uses Pluggy's English names because the documentation lists the names of the tree but not the ids.
/// A default category is found by its icon, which stays the same in any language (as in the demo data).
/// </remarks>
public static class PluggyCategorySuggestions
{
    private static readonly Dictionary<string, string> IconsByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Income"] = "coins",
        ["Shopping"] = "shopping-bag",
        ["Digital services"] = "repeat",
        ["Groceries"] = "shopping-cart",
        ["Food and drinks"] = "utensils",
        ["Taxes"] = "receipt",
        ["Bank fees"] = "receipt",
        ["Housing"] = "house",
        ["Healthcare"] = "heart-pulse",
        ["Transportation"] = "car",
        ["Leisure"] = "gamepad-2",
    };

    /// <summary>Pluggy's English name of each top-level category with a suggestion, and the icon it points to.</summary>
    public static IReadOnlyDictionary<string, string> All => IconsByName;

    /// <returns>The icon of the suggested default category, or null when there is no suggestion.</returns>
    public static string? IconFor(PluggyCategoryNode category) =>
        category.IsTopLevel && IconsByName.TryGetValue(category.Description.Trim(), out var icon) ? icon : null;
}
