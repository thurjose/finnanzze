using AwesomeAssertions;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Rules;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Rules;

public class CategoryChooserTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();

    // A small piece of Pluggy's tree, with three levels under Transportation
    private static readonly PluggyCategoryNode[] Catalogue =
    [
        new("01000000", "Income", null),
        new("01010000", "Salary", "01000000"),
        new("05000000", "Transfers", null),
        new("05070000", "Transfer - PIX", "05000000"),
        new("08000000", "Shopping", null),
        new("08010000", "Online shopping", "08000000"),
        new("19000000", "Transportation", null),
        new("19100000", "Automotive", "19000000"),
        new("19100100", "Gas stations", "19100000"),
    ];

    private static readonly IReadOnlyList<Category> Defaults = DefaultCategories.CreateFor(UserId, "en");

    private static Guid Default(string icon) => Defaults.Single(category => category.Icon == icon).Id;

    private static Transaction Imported(string? pluggyCategoryId, string description = "Some purchase", decimal amount = -20m) =>
        Transaction.CreateImported(
            UserId,
            AccountId,
            new ImportedData("tx-1", amount, new DateOnly(2026, 12, 10), description, false, null, false, pluggyCategoryId)).Value;

    private static CategoryChooser Chooser(
        IEnumerable<CategoryRule>? rules = null,
        IEnumerable<CategoryMapping>? mappings = null,
        IEnumerable<Category>? categories = null) =>
        CategoryChooser.Create(rules ?? [], mappings ?? [], Catalogue, categories ?? Defaults);

    private static CategoryRule Rule(string contains, Guid categoryId) =>
        CategoryRule.Create(UserId, 0, new CategoryRuleData(categoryId, contains, null, null, null, null, null, null)).Value;

    [Fact]
    public void For_RuleThatMatches_WinsOverTheMapping()
    {
        var chooser = Chooser(rules: [Rule("posto", Default("receipt"))]);

        chooser.For(Imported("19100100", "Posto Ipiranga")).Should().Be(Default("receipt"));
    }

    [Fact]
    public void For_NoRuleMatches_UsesTheSuggestionOfTheExactCategory()
    {
        var chooser = Chooser(rules: [Rule("ifood", Default("utensils"))]);

        chooser.For(Imported("08000000")).Should().Be(Default("shopping-bag"));
    }

    [Fact]
    public void For_CategoryWithoutSuggestion_UsesThatOfItsParent()
    {
        Chooser().For(Imported("08010000")).Should().Be(Default("shopping-bag"));
    }

    [Fact]
    public void For_ThirdLevelCategory_WalksUpTheWholeTree()
    {
        Chooser().For(Imported("19100100")).Should().Be(Default("car"));
    }

    [Fact]
    public void For_UserMapping_WinsOverTheSuggestion()
    {
        var mapping = CategoryMapping.Create(UserId, "08000000", Default("ellipsis"));

        Chooser(mappings: [mapping]).For(Imported("08010000")).Should().Be(Default("ellipsis"));
    }

    [Fact]
    public void For_UserMappingOfTheExactCategory_WinsOverThatOfTheParent()
    {
        var parent = CategoryMapping.Create(UserId, "08000000", Default("ellipsis"));
        var exact = CategoryMapping.Create(UserId, "08010000", Default("repeat"));

        Chooser(mappings: [parent, exact]).For(Imported("08010000")).Should().Be(Default("repeat"));
    }

    [Fact]
    public void For_MappingWithoutCategory_SendsToTheReviewWithoutTryingTheParent()
    {
        var review = CategoryMapping.Create(UserId, "08010000", null);

        Chooser(mappings: [review]).For(Imported("08010000")).Should().BeNull();
    }

    [Fact]
    public void For_CategoryWithoutMappingNorSuggestion_SendsToTheReview()
    {
        Chooser().For(Imported("05070000")).Should().BeNull();
    }

    [Fact]
    public void For_TransactionWithoutPluggyCategory_SendsToTheReview()
    {
        Chooser().For(Imported(null)).Should().BeNull();
    }

    [Fact]
    public void For_CategoryUnknownToTheCatalogue_UsesOnlyAUserMapping()
    {
        var mapping = CategoryMapping.Create(UserId, "99000000", Default("coins"));

        Chooser().For(Imported("99000000")).Should().BeNull();
        Chooser(mappings: [mapping]).For(Imported("99000000")).Should().Be(Default("coins"));
    }

    [Fact]
    public void For_SuggestionToADeletedDefaultCategory_GivesNoCategory()
    {
        var withoutShopping = Defaults.Where(category => category.Icon != "shopping-bag").ToList();

        Chooser(categories: withoutShopping).For(Imported("08000000")).Should().BeNull();
    }

    [Fact]
    public void For_RuleOrMappingToADeletedCategory_IsIgnored()
    {
        var deleted = Guid.CreateVersion7();
        var chooser = Chooser(
            rules: [Rule("posto", deleted)],
            mappings: [CategoryMapping.Create(UserId, "19000000", deleted)]);

        chooser.For(Imported("19100100", "Posto Ipiranga")).Should().BeNull("the mapping of a deleted category sends to the review");
    }

    [Fact]
    public void Resolve_TellsWhetherTheUserChoseTheExactCategory()
    {
        var resolver = new CategoryMappingResolver(
            Catalogue, [CategoryMapping.Create(UserId, "08000000", Default("ellipsis"))], Defaults);

        resolver.Resolve("08000000").Should().Be(new MappingChoice(Default("ellipsis"), ChosenByUser: true));
        resolver.Resolve("08010000").Should().Be(new MappingChoice(Default("ellipsis"), ChosenByUser: false));
        resolver.Resolve("19000000").Should().Be(new MappingChoice(Default("car"), ChosenByUser: false));
        resolver.Resolve("05000000").Should().Be(new MappingChoice(null, ChosenByUser: false));
    }

    [Fact]
    public void Resolve_LoopInTheTree_StopsWithoutACategory()
    {
        var resolver = new CategoryMappingResolver(
            [new("10000000", "A", "20000000"), new("20000000", "B", "10000000")], [], Defaults);

        resolver.Resolve("10000000").CategoryId.Should().BeNull();
    }
}
