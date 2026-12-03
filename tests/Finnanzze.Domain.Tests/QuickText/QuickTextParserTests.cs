using System.Globalization;
using AwesomeAssertions;
using Finnanzze.Domain.QuickText;
using Xunit;

namespace Finnanzze.Domain.Tests.QuickText;

public class QuickTextParserTests
{
    [Theory]
    [InlineData("ifood 48,90", "-48.90", "ifood")]
    [InlineData("48,90 ifood", "-48.90", "ifood")]
    [InlineData("  almoço   com a Ana  32 ", "-32", "almoço com a Ana")]
    [InlineData("aluguel 1.234,56", "-1234.56", "aluguel")]
    [InlineData("notebook 1.234.567", "-1234567", "notebook")]
    [InlineData("mercado R$ 184,3", "-184.30", "mercado")]
    [InlineData("mercado R$184,35", "-184.35", "mercado")]
    [InlineData("café 5.50", "-5.50", "café")]
    [InlineData("+35 pix do Lucas", "35", "pix do Lucas")]
    [InlineData("pix do Lucas +35,10", "35.10", "pix do Lucas")]
    [InlineData("padaria -12", "-12", "padaria")]
    public void Parse_ReadsAmountAndDescription(string text, string amount, string description)
    {
        var entry = QuickTextParser.Parse(text).Value;

        entry.Amount.Should().Be(decimal.Parse(amount, CultureInfo.InvariantCulture));
        entry.Description.Should().Be(description);
    }

    [Theory]
    [InlineData("2 pizzas 89,90", "-89.90", "2 pizzas")]
    [InlineData("89,90 em 2 pizzas", "-89.90", "em 2 pizzas")]
    [InlineData("uber 99 23", "-23", "uber 99")]
    public void Parse_WithMoreThanOneNumber_PrefersCents_AndThenTheLastOne(string text, string amount, string description)
    {
        var entry = QuickTextParser.Parse(text).Value;

        entry.Amount.Should().Be(decimal.Parse(amount, CultureInfo.InvariantCulture));
        entry.Description.Should().Be(description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ifood")]
    [InlineData("loja99 sem valor")]
    [InlineData("ifood 0,00")]
    [InlineData("ifood 99999999999999999999")]
    public void Parse_WithoutAUsableAmount_Fails(string text)
    {
        QuickTextParser.Parse(text).Error.Should().Be(QuickTextErrors.NoAmount);
    }

    [Theory]
    [InlineData("48,90")]
    [InlineData("R$ 48,90")]
    public void Parse_WithoutDescription_Fails(string text)
    {
        QuickTextParser.Parse(text).Error.Should().Be(QuickTextErrors.NoDescription);
    }
}
