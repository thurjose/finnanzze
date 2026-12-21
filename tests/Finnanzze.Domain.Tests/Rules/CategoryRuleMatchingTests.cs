using AwesomeAssertions;
using Finnanzze.Domain.Rules;
using Xunit;

namespace Finnanzze.Domain.Tests.Rules;

public class CategoryRuleMatchingTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid CategoryId = Guid.CreateVersion7();
    private static readonly Guid AccountId = Guid.CreateVersion7();

    private static CategoryRule Rule(
        string? contains = null,
        string? startsWith = null,
        string? document = null,
        Guid? accountId = null,
        RuleDirection? direction = null,
        decimal? min = null,
        decimal? max = null,
        int position = 0,
        Guid? categoryId = null) =>
        CategoryRule.Create(
            UserId,
            position,
            new CategoryRuleData(categoryId ?? CategoryId, contains, startsWith, document, accountId, direction, min, max)).Value;

    private static RuleSubject Subject(
        string description = "Compra no débito", decimal amount = -50m, string? document = null, Guid? accountId = null) =>
        new(accountId ?? AccountId, amount, description, document);

    [Theory]
    [InlineData("PADARIA SAO JOAO LTDA")]
    [InlineData("padaria são joão ltda")]
    [InlineData("Pix  enviado   Padaria   São João")]
    public void Matches_DescriptionContains_IgnoresCaseAccentsAndRepeatedSpaces(string description)
    {
        Rule(contains: "Padaria  São João").Matches(Subject(description)).Should().BeTrue();
    }

    [Fact]
    public void Matches_DescriptionContains_FailsWhenThePieceIsMissing()
    {
        Rule(contains: "padaria").Matches(Subject("Mercado Central")).Should().BeFalse();
    }

    [Theory]
    [InlineData("Uber *Trip", true)]
    [InlineData("  UBER trip", true)]
    [InlineData("Pix para Uber", false)]
    public void Matches_DescriptionStartsWith_LooksOnlyAtTheBeginning(string description, bool expected)
    {
        Rule(startsWith: "uber").Matches(Subject(description)).Should().Be(expected);
    }

    [Fact]
    public void Matches_Cedilla_IsComparedAsItsLetter()
    {
        Rule(contains: "acougue").Matches(Subject("AÇOUGUE BOM PREÇO")).Should().BeTrue();
    }

    [Theory]
    [InlineData("12345678000199", true)]
    [InlineData("12.345.678/0001-99", true)]
    [InlineData("98765432000199", false)]
    [InlineData(null, false)]
    public void Matches_CounterpartDocument_ComparesTheDigits(string? document, bool expected)
    {
        Rule(document: "12.345.678/0001-99").Matches(Subject(document: document)).Should().Be(expected);
    }

    [Fact]
    public void Matches_Account_MustBeTheSame()
    {
        var rule = Rule(accountId: AccountId);

        rule.Matches(Subject(accountId: AccountId)).Should().BeTrue();
        rule.Matches(Subject(accountId: Guid.CreateVersion7())).Should().BeFalse();
    }

    [Theory]
    [InlineData(RuleDirection.Income, 10, true)]
    [InlineData(RuleDirection.Income, -10, false)]
    [InlineData(RuleDirection.Expense, -10, true)]
    [InlineData(RuleDirection.Expense, 10, false)]
    public void Matches_Direction_FollowsTheSignOfTheAmount(RuleDirection direction, decimal amount, bool expected)
    {
        Rule(direction: direction).Matches(Subject(amount: amount)).Should().Be(expected);
    }

    [Theory]
    [InlineData(-9.99, false)]
    [InlineData(-10, true)]
    [InlineData(-50, true)]
    [InlineData(50, true)]
    [InlineData(-100, true)]
    [InlineData(-100.01, false)]
    public void Matches_AmountRange_UsesTheAbsoluteAmountInclusive(decimal amount, bool expected)
    {
        Rule(min: 10m, max: 100m).Matches(Subject(amount: amount)).Should().Be(expected);
    }

    [Fact]
    public void Matches_OnlyMinimumOrOnlyMaximum_LeavesTheOtherSideOpen()
    {
        Rule(min: 10m).Matches(Subject(amount: -1_000_000m)).Should().BeTrue();
        Rule(max: 10m).Matches(Subject(amount: 0.01m)).Should().BeTrue();
    }

    [Fact]
    public void Matches_EveryConditionThatIsSet_MustMatchAtTheSameTime()
    {
        var rule = Rule(contains: "uber", direction: RuleDirection.Expense, max: 100m);

        rule.Matches(Subject("Uber trip", -30m)).Should().BeTrue();
        rule.Matches(Subject("Uber trip", 30m)).Should().BeFalse("it is income");
        rule.Matches(Subject("Uber trip", -300m)).Should().BeFalse("it is above the range");
        rule.Matches(Subject("99 trip", -30m)).Should().BeFalse("the description differs");
    }

    [Fact]
    public void FirstMatch_PicksTheLowestPositionThatMatches()
    {
        var later = Rule(contains: "uber", position: 2, categoryId: Guid.CreateVersion7());
        var first = Rule(contains: "trip", position: 1, categoryId: Guid.CreateVersion7());
        var notMatching = Rule(contains: "ifood", position: 0);

        var rules = new RuleSet([later, notMatching, first]);

        rules.FirstMatch(Subject("Uber trip")).Should().BeSameAs(first);
        rules.FirstMatch(Subject("Uber eats")).Should().BeSameAs(later);
        rules.FirstMatch(Subject("Mercado")).Should().BeNull();
    }

    [Theory]
    [InlineData("  São   Paulo  ", "SAO PAULO")]
    [InlineData("Café\tda manhã", "CAFE DA MANHA")]
    [InlineData("", "")]
    public void Normalize_DropsAccentsCaseAndExtraSpaces(string text, string expected)
    {
        RuleText.Normalize(text).Should().Be(expected);
    }
}
