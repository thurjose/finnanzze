using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Categories;

public sealed class Category : Entity
{
    public const int NameMaxLength = 60;
    public const int IconMaxLength = 40;
    public const int ColorLength = 7;

    // Used by EF Core when it loads a category from the database
    private Category()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public CategoryKind Kind { get; private set; }

    /// <summary>Name of a Lucide icon, such as shopping-cart.</summary>
    public string Icon { get; private set; } = string.Empty;

    /// <summary>Color in the #RRGGBB format.</summary>
    public string Color { get; private set; } = string.Empty;

    public static Result<Category> Create(Guid userId, string name, CategoryKind kind, string icon, string color)
    {
        var category = new Category { UserId = userId, Kind = kind };

        return category.Update(name, icon, color) is { } error
            ? Result.Failure<Category>(error)
            : Result.Success(category);
    }

    /// <returns>The error that kept the category unchanged, or null when it was updated.</returns>
    public DomainError? Update(string name, string icon, string color)
    {
        name = name.Trim();

        if (name.Length is 0 or > NameMaxLength)
        {
            return CategoryErrors.InvalidName;
        }

        if (icon.Length is 0 or > IconMaxLength || !icon.All(IsIconCharacter))
        {
            return CategoryErrors.InvalidIcon;
        }

        if (color.Length != ColorLength || color[0] != '#' || !color.Skip(1).All(char.IsAsciiHexDigit))
        {
            return CategoryErrors.InvalidColor;
        }

        Name = name;
        Icon = icon;
        Color = color;
        return null;
    }

    private static bool IsIconCharacter(char character) =>
        char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-';
}
