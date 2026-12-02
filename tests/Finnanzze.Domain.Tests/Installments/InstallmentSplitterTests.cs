using AwesomeAssertions;
using Finnanzze.Domain.Installments;
using Xunit;

namespace Finnanzze.Domain.Tests.Installments;

public class InstallmentSplitterTests
{
    [Fact]
    public void Split_WhenDivisionIsExact_ReturnsEqualInstallments()
    {
        var result = InstallmentSplitter.Split(1200m, 12);

        result.Value.Should().HaveCount(12).And.OnlyContain(amount => amount == 100m);
    }

    [Fact]
    public void Split_WhenCentsAreLeftOver_AddsThemToTheFirstInstallment()
    {
        var result = InstallmentSplitter.Split(1000m, 3);

        result.Value.Should().Equal(333.34m, 333.33m, 333.33m);
    }

    [Fact]
    public void Split_WhenSeveralCentsAreLeftOver_KeepsThemAllInTheFirstInstallment()
    {
        var result = InstallmentSplitter.Split(100m, 6);

        result.Value.Should().Equal(16.70m, 16.66m, 16.66m, 16.66m, 16.66m, 16.66m);
    }

    [Fact]
    public void Split_IntoOneInstallment_ReturnsTheTotal()
    {
        var result = InstallmentSplitter.Split(49.90m, 1);

        result.Value.Should().Equal(49.90m);
    }

    [Fact]
    public void Split_OfOneCentPerInstallment_IsAllowed()
    {
        var result = InstallmentSplitter.Split(0.03m, 3);

        result.Value.Should().Equal(0.01m, 0.01m, 0.01m);
    }

    [Theory]
    [InlineData("0.05", 2)]
    [InlineData("99.99", 7)]
    [InlineData("1234.56", 11)]
    [InlineData("2899.00", 24)]
    [InlineData("999999999.99", 48)]
    public void Split_AlwaysAddsUpToTheTotal(string totalText, int count)
    {
        var total = decimal.Parse(totalText, System.Globalization.CultureInfo.InvariantCulture);

        var result = InstallmentSplitter.Split(total, count);

        result.Value.Should().HaveCount(count).And.OnlyContain(amount => amount > 0);
        result.Value.Sum().Should().Be(total);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Split_WhenCountIsNotPositive_Fails(int count)
    {
        var result = InstallmentSplitter.Split(100m, count);

        result.Error.Should().Be(InstallmentErrors.InvalidCount);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("10.001")]
    public void Split_WhenTotalIsNotAPositiveAmountInCents_Fails(string totalText)
    {
        var total = decimal.Parse(totalText, System.Globalization.CultureInfo.InvariantCulture);

        var result = InstallmentSplitter.Split(total, 2);

        result.Error.Should().Be(InstallmentErrors.InvalidTotal);
    }

    [Fact]
    public void Split_WhenThereIsLessThanOneCentPerInstallment_Fails()
    {
        var result = InstallmentSplitter.Split(0.05m, 10);

        result.Error.Should().Be(InstallmentErrors.TotalTooSmall);
    }
}
