namespace Finnanzze.Domain.Categories;

/// <summary>Categories copied to each new user, who can then rename, change or delete them.</summary>
public static class DefaultCategories
{
    private static readonly Template[] Templates =
    [
        new("Alimentação", "Food", CategoryKind.Expense, "utensils", "#D98A1C"),
        new("Mercado", "Groceries", CategoryKind.Expense, "shopping-cart", "#B7791F"),
        new("Moradia", "Housing", CategoryKind.Expense, "house", "#5A6B85"),
        new("Contas da casa", "Utilities", CategoryKind.Expense, "plug", "#4A7A8C"),
        new("Transporte", "Transport", CategoryKind.Expense, "car", "#2D8CD6"),
        new("Saúde", "Health", CategoryKind.Expense, "heart-pulse", "#D9487A"),
        new("Educação", "Education", CategoryKind.Expense, "graduation-cap", "#4C6FD1"),
        new("Lazer", "Leisure", CategoryKind.Expense, "gamepad-2", "#9B4DBA"),
        new("Assinaturas", "Subscriptions", CategoryKind.Expense, "repeat", "#1AA39A"),
        new("Compras", "Shopping", CategoryKind.Expense, "shopping-bag", "#C0653A"),
        new("Tarifas e impostos", "Fees and taxes", CategoryKind.Expense, "receipt", "#7A7F8C"),
        new("Outros gastos", "Other expenses", CategoryKind.Expense, "ellipsis", "#8A8F9C"),
        new("Salário", "Salary", CategoryKind.Income, "briefcase", "#2F8F6B"),
        new("Pix recebido", "Pix received", CategoryKind.Income, "arrow-down-left", "#3A9D8F"),
        new("Outras receitas", "Other income", CategoryKind.Income, "coins", "#6B8F3A"),
    ];

    /// <param name="userId">Owner of the new categories.</param>
    /// <param name="culture">Interface language, such as pt-BR. Any other language than Portuguese gets English.</param>
    public static IReadOnlyList<Category> CreateFor(Guid userId, string culture)
    {
        var isPortuguese = culture.StartsWith("pt", StringComparison.OrdinalIgnoreCase);

        return
        [
            .. Templates.Select(template => Category.Create(
                userId,
                isPortuguese ? template.PortugueseName : template.EnglishName,
                template.Kind,
                template.Icon,
                template.Color).Value),
        ];
    }

    private sealed record Template(
        string PortugueseName, string EnglishName, CategoryKind Kind, string Icon, string Color);
}
