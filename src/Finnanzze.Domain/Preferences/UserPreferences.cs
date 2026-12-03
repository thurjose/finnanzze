using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Preferences;

public enum ThemePreference
{
    Auto = 1,
    Light = 2,
    Dark = 3,
}

public enum BrandColor
{
    Indigo = 1,
    Blue = 2,
    Teal = 3,
    Slate = 4,
    Violet = 5,
    Plum = 6,
    Graphite = 7,
}

public enum LanguagePreference
{
    Auto = 1,
    Portuguese = 2,
    English = 3,
}

/// <summary>How the user wants the interface. Without a saved row, the default values apply.</summary>
public sealed class UserPreferences : Entity
{
    public UserPreferences(Guid userId)
    {
        UserId = userId;
    }

    public ThemePreference Theme { get; private set; } = ThemePreference.Auto;

    public BrandColor Color { get; private set; } = BrandColor.Indigo;

    public LanguagePreference Language { get; private set; } = LanguagePreference.Auto;

    public void Update(ThemePreference theme, BrandColor color, LanguagePreference language)
    {
        Theme = theme;
        Color = color;
        Language = language;
    }
}
