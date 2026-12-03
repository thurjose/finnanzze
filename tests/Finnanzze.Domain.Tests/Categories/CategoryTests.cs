using AwesomeAssertions;
using Finnanzze.Domain.Categories;
using Xunit;

namespace Finnanzze.Domain.Tests.Categories;

public class CategoryTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Create_WithValidData_KeepsTheData()
    {
        var category = Category.Create(UserId, " Food ", CategoryKind.Expense, "utensils", "#D98A1C").Value;

        category.UserId.Should().Be(UserId);
        category.Name.Should().Be("Food");
        category.Kind.Should().Be(CategoryKind.Expense);
        category.Icon.Should().Be("utensils");
        category.Color.Should().Be("#D98A1C");
    }

    [Fact]
    public void Update_ChangesTheData_OnlyWhenItIsValid()
    {
        var category = Category.Create(UserId, "Food", CategoryKind.Expense, "utensils", "#D98A1C").Value;

        category.Update("Other", "house", "red").Should().Be(CategoryErrors.InvalidColor);
        category.Name.Should().Be("Food");

        category.Update("Home", "house", "#5A6B85").Should().BeNull();
        (category.Name, category.Icon, category.Color).Should().Be(("Home", "house", "#5A6B85"));
    }

    [Fact]
    public void Create_WithoutName_Fails()
    {
        Category.Create(UserId, " ", CategoryKind.Expense, "utensils", "#D98A1C")
            .Error.Should().Be(CategoryErrors.InvalidName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Utensils Icon")]
    public void Create_WithMalformedIcon_Fails(string icon)
    {
        Category.Create(UserId, "Food", CategoryKind.Expense, icon, "#D98A1C")
            .Error.Should().Be(CategoryErrors.InvalidIcon);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#FFF")]
    [InlineData("#GGGGGG")]
    public void Create_WithMalformedColor_Fails(string color)
    {
        Category.Create(UserId, "Food", CategoryKind.Expense, "utensils", color)
            .Error.Should().Be(CategoryErrors.InvalidColor);
    }

    [Theory]
    [InlineData("pt-BR", "Alimentação")]
    [InlineData("en-US", "Food")]
    [InlineData("fr-FR", "Food")]
    public void DefaultCategories_AreNamedInTheUserLanguage(string culture, string expectedName)
    {
        var categories = DefaultCategories.CreateFor(UserId, culture);

        categories.Should().Contain(category => category.Name == expectedName);
    }

    [Fact]
    public void DefaultCategories_CoverIncomeAndExpense_WithoutRepeatedNames()
    {
        var categories = DefaultCategories.CreateFor(UserId, "pt-BR");

        categories.Should().HaveCount(15).And.OnlyContain(category => category.UserId == UserId);
        categories.Select(category => category.Name).Should().OnlyHaveUniqueItems();
        categories.Select(category => category.Kind).Should().Contain([CategoryKind.Income, CategoryKind.Expense]);
    }
}
