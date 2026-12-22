using AwesomeAssertions;
using Finnanzze.Domain.BillImport;
using Xunit;

namespace Finnanzze.Domain.Tests.BillImport;

/// <summary>
/// The words sit where the probe found them on a real bill (D-116), with made-up shops and amounts: the description
/// at x=103, the amount in reais ending at x=560, the day 6 points above its line and the month 6 below.
/// </summary>
public class BradescoBillReaderTests
{
    private readonly List<BillWord> _words = [];

    private BradescoBillReaderTests Text(int page, double left, double bottom, string text)
    {
        foreach (var word in text.Split(' '))
        {
            _words.Add(new BillWord(page, left, left + (word.Length * 4.5), bottom, word));
            left += (word.Length * 4.5) + 2;
        }

        return this;
    }

    private BradescoBillReaderTests Header(string dueDate = "10/01/2027") =>
        Text(1, 271, 738, "Fatura")
            .Text(1, 213, 610, $"Data de vencimento: {dueDate}")
            .Text(1, 36, 484, "Data")
            .Text(1, 60, 484, "Lançamentos")
            .Text(1, 314, 484, "Cidade de Origem")
            .Text(1, 400, 484, "Valor (US$)")
            .Text(1, 461, 484, "Cotação (US$)")
            .Text(1, 531, 484, "Valor (R$)");

    /// <summary>A purchase, with its day above and its month below when given.</summary>
    private BradescoBillReaderTests Row(double bottom, string description, string amount, string? day = null, string? month = null, int page = 1)
    {
        if (day is not null)
        {
            Text(page, 43, bottom + 6, day);
        }

        if (month is not null)
        {
            Text(page, 41, bottom - 6, month);
        }

        Text(page, 103, bottom, description);
        return Text(page, 560 - (amount.Length * 4.5), bottom, amount);
    }

    private ParsedBill Read()
    {
        var result = BradescoBillReader.Read(_words);
        result.IsSuccess.Should().BeTrue(result.IsSuccess ? "" : result.Error.Code);
        return result.Value;
    }

    [Fact]
    public void Read_FindsTheDueDateAndEachPurchaseWithItsDay()
    {
        Header().Row(434, "PADARIA CENTRAL", "18,50", "14", "DEZ").Row(390, "MERCADO BOM", "1.234,56");

        var bill = Read();

        bill.DueDate.Should().Be(new DateOnly(2027, 1, 10));
        bill.Lines.Should().Equal(
            new BillLine(new DateOnly(2026, 12, 14), "PADARIA CENTRAL", -18.50m, null, null, false),
            new BillLine(new DateOnly(2026, 12, 14), "MERCADO BOM", -1234.56m, null, null, false));
        bill.Total.Should().Be(1253.06m);
    }

    [Fact]
    public void Read_TakesTheYearOfTheDueDate_OrTheOneBefore()
    {
        Header("10/01/2027").Row(434, "LOJA A", "10,00", "05", "JAN").Row(390, "LOJA B", "20,00", "28", "DEZ");

        Read().Lines.Select(line => line.Date).Should().Equal(new DateOnly(2027, 1, 5), new DateOnly(2026, 12, 28));
    }

    [Fact]
    public void Read_PutsAnInstallmentBoughtAYearAgoInThePast()
    {
        // February of the due date's year would be after it, so it is the February before
        Header("10/02/2027").Row(434, "LOJA ( 12/12 )", "50,00", "20", "FEV");

        Read().Lines.Single().Date.Should().Be(new DateOnly(2026, 2, 20));
    }

    [Fact]
    public void Read_SplitsTheInstallmentFromTheDescription()
    {
        Header().Row(304, "LOJA ONLINE ( 02/10 )", "120,00", "07", "DEZ");

        Read().Lines.Single().Should().BeEquivalentTo(new { Description = "LOJA ONLINE", InstallmentNumber = 2, InstallmentCount = 10, Amount = -120m });
    }

    [Theory]
    [InlineData("LOJA ( 00/10 )")]
    [InlineData("LOJA ( 11/10 )")]
    [InlineData("LOJA ( 01/01 )")]
    public void Read_KeepsAnImpossibleInstallmentInTheDescription(string description)
    {
        Header().Row(304, description, "120,00", "07", "DEZ");

        Read().Lines.Single().Should().BeEquivalentTo(new { Description = description, InstallmentNumber = (int?)null });
    }

    [Fact]
    public void Read_TakesAMinusBeforeTheAmountAsACredit()
    {
        Header().Row(434, "ESTORNO LOJA", "-45,90", "14", "DEZ");

        Read().Lines.Single().Amount.Should().Be(45.90m);
    }

    [Fact]
    public void Read_MarksALineWithDollarsAsForeign_AndKeepsTheAmountInReais()
    {
        Header().Row(434, "APP STORE", "54,80", "14", "DEZ");
        Text(1, 410, 434, "9,99").Text(1, 470, 434, "5,4856");

        Read().Lines.Single().Should().BeEquivalentTo(new { Description = "APP STORE", Amount = -54.80m, IsForeign = true });
    }

    [Fact]
    public void Read_LeavesTheCityOutOfTheDescription()
    {
        Header().Row(434, "PADARIA", "18,50", "14", "DEZ");
        Text(1, 314, 434, "CURITIBA");

        Read().Lines.Single().Description.Should().Be("PADARIA");
    }

    [Fact]
    public void Read_GoesOnToTheNextPage_AndStopsAtTheRates()
    {
        Header().Row(434, "LOJA A", "10,00", "14", "DEZ")
            .Row(730, "LOJA B", "20,00", page: 2)
            .Row(686, "LOJA C", "30,00", "02", "NOV", page: 2);
        Text(3, 36, 712, "Taxas Mensais").Text(3, 36, 680, "Pagamento de fatura:").Text(3, 540, 680, "12,34");

        Read().Lines.Select(line => (line.Description, line.Date)).Should().Equal(
            ("LOJA A", new DateOnly(2026, 12, 14)),
            ("LOJA B", new DateOnly(2026, 12, 14)),
            ("LOJA C", new DateOnly(2026, 11, 2)));
    }

    [Fact]
    public void Read_IgnoresTheNumbersAboveTheTable()
    {
        Header().Row(434, "LOJA", "10,00", "14", "DEZ");
        Text(1, 540, 560, "999,99");

        Read().Lines.Should().ContainSingle();
    }

    [Fact]
    public void Read_AcceptsABillWithoutPurchases()
    {
        Header();

        Read().Lines.Should().BeEmpty();
    }

    [Fact]
    public void Read_WithoutWords_SaysThePdfHasNoText() =>
        BradescoBillReader.Read([]).Error.Should().Be(BillImportErrors.NoText);

    [Fact]
    public void Read_WithoutTheTable_IsAnUnknownLayout()
    {
        Text(1, 213, 610, "Data de vencimento: 10/01/2027").Text(1, 103, 434, "LOJA").Text(1, 540, 434, "10,00");

        BradescoBillReader.Read(_words).Error.Should().Be(BillImportErrors.UnknownLayout);
    }

    [Fact]
    public void Read_WithoutADayForTheFirstPurchase_IsAnUnknownLayout()
    {
        Header().Row(434, "LOJA", "10,00");

        BradescoBillReader.Read(_words).Error.Should().Be(BillImportErrors.UnknownLayout);
    }

    [Fact]
    public void Read_WithADayThatTheMonthDoesNotHave_IsAnUnknownLayout()
    {
        Header().Row(434, "LOJA", "10,00", "31", "NOV");

        BradescoBillReader.Read(_words).Error.Should().Be(BillImportErrors.UnknownLayout);
    }
}

public class BillLineKeysTests
{
    private static readonly BillLine Coffee = new(new DateOnly(2026, 12, 14), "CAFE", -8m, null, null, false);

    [Fact]
    public void For_GivesTheSameIdsToTheSameBill() =>
        BillLineKeys.For([Coffee, Coffee with { Amount = -9m }]).Should().Equal(BillLineKeys.For([Coffee, Coffee with { Amount = -9m }]));

    [Fact]
    public void For_TellsTwoEqualLinesApart_AndFitsTheColumn()
    {
        var keys = BillLineKeys.For([Coffee, Coffee]);

        keys.Should().OnlyHaveUniqueItems();
        keys.Should().OnlyContain(key => key.StartsWith(BillLineKeys.Prefix, StringComparison.Ordinal) && key.Length <= 64);
    }

    [Fact]
    public void For_ChangesWithTheInstallment() =>
        BillLineKeys.For([Coffee with { InstallmentNumber = 1, InstallmentCount = 3 }])
            .Should().NotEqual(BillLineKeys.For([Coffee with { InstallmentNumber = 2, InstallmentCount = 3 }]));
}
