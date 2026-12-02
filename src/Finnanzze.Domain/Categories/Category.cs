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
        name = name.Trim();

        if (name.Length is 0 or > NameMaxLength)
        {
            return Result.Failure<Category>(CategoryErrors.InvalidName);
        }

        if (icon.Length is 0 or > IconMaxLength || !icon.All(IsIconCharacter))
        {
            return Result.Failure<Category>(CategoryErrors.InvalidIcon);
        }

        if (color.Length != ColorLength || color[0] != '#' || !color.Skip(1).All(char.IsAsciiHexDigit))
        {
            return Result.Failure<Category>(CategoryErrors.InvalidColor);
        }

        return Result.Success(new Category
        {
            UserId = userId,
            Name = name,
            Kind = kind,
            Icon = icon,
            Color = color,
        });
    }

    private static bool IsIconCharacter(char character) =>
        char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-';
}
