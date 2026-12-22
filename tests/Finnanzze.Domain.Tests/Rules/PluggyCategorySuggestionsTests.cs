using AwesomeAssertions;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Rules;
using Xunit;

namespace Finnanzze.Domain.Tests.Rules;

public class PluggyCategorySuggestionsTests
{
    [Fact]
    public void All_PointToIconsOfDefaultCategories()
    {
        var icons = DefaultCategories.CreateFor(Guid.CreateVersion7(), "en").Select(category => category.Icon);

        PluggyCategorySuggestions.All.Values.Should().BeSubsetOf(icons);
    }

    [Theory]
    [InlineData("Groceries", "shopping-cart")]
    [InlineData("food and drinks", "utensils")]
    [InlineData(" Healthcare ", "heart-pulse")]
    public void IconFor_TopLevelCategory_IgnoresCaseAndSpaces(string description, string icon)
    {
        PluggyCategorySuggestions.IconFor(new PluggyCategoryNode("00000000", description, null)).Should().Be(icon);
    }

    [Fact]
    public void IconFor_ChildCategoryWithTheSameName_HasNoSuggestion()
    {
        PluggyCategorySuggestions.IconFor(new PluggyCategoryNode("00010000", "Groceries", "00000000")).Should().BeNull();
    }

    [Theory]
    [InlineData("Transfers")]
    [InlineData("Same person transfer")]
    [InlineData("Investments")]
    public void IconFor_CategoryWithoutAClearMatch_HasNoSuggestion(string description)
    {
        PluggyCategorySuggestions.IconFor(new PluggyCategoryNode("00000000", description, null)).Should().BeNull();
    }
}
