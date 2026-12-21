using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Rules;

/// <summary>
/// Which category of the user a Pluggy category becomes (D-064). It starts filled with a suggestion and the user
/// can change it; without a category, the transaction goes to the review.
/// </summary>
public sealed class CategoryMapping : Entity
{
    public const int PluggyCategoryIdMaxLength = 16;

    // Used by EF Core when it loads a mapping from the database
    private CategoryMapping()
    {
    }

    /// <summary>The id of the category at Pluggy, such as 05010000.</summary>
    public string PluggyCategoryId { get; private set; } = string.Empty;

    public Guid? CategoryId { get; private set; }

    public static CategoryMapping Create(Guid userId, string pluggyCategoryId, Guid? categoryId) =>
        new() { UserId = userId, PluggyCategoryId = pluggyCategoryId, CategoryId = categoryId };

    public void ChangeTo(Guid? categoryId) => CategoryId = categoryId;
}
