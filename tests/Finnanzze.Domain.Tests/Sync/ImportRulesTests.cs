using AwesomeAssertions;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Domain.Tests.Sync;

public class ImportRulesTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    [Theory]
    // Bank account: Pluggy's sign already matches the app
    [InlineData(-200.15, true, -200.15)]
    [InlineData(350.25, false, 350.25)]
    // Credit card: Pluggy sends a purchase as positive and a refund as negative (D-111)
    [InlineData(100, true, -100)]
    [InlineData(-30.5, false, 30.5)]
    public void SignedAmount_FollowsTheTypeAndNotPluggysSign(double amount, bool isDebit, double expected) =>
        ImportRules.SignedAmount((decimal)amount, isDebit).Should().Be((decimal)expected);

    [Fact]
    public void LocalDate_ConvertsARealTimeToSaoPaulo()
    {
        // A Pix at 22:19 in São Paulo arrives at 01:19 UTC of the next day
        var date = ImportRules.LocalDate(new DateTimeOffset(2026, 12, 10, 1, 19, 18, TimeSpan.Zero), SaoPaulo);

        date.Should().Be(new DateOnly(2026, 12, 9));
    }

    [Fact]
    public void LocalDate_KeepsTheDayOfAPlainDateAtMidnightUtc()
    {
        var date = ImportRules.LocalDate(new DateTimeOffset(2027, 1, 18, 0, 0, 0, TimeSpan.Zero), SaoPaulo);

        date.Should().Be(new DateOnly(2027, 1, 18));
    }

    [Fact]
    public void LocalDate_KeepsMidnightInSaoPauloOnTheSameDay()
    {
        var date = ImportRules.LocalDate(new DateTimeOffset(2026, 3, 5, 3, 0, 0, TimeSpan.Zero), SaoPaulo);

        date.Should().Be(new DateOnly(2026, 3, 5));
    }

    [Fact]
    public void Parties_OnAnOutgoingPayment_TheOtherPartyIsTheReceiver()
    {
        var (counterpart, samePerson) = ImportRules.Parties(isDebit: true, payer: "000.000.000-00", receiver: "11.111.111/0001-11");

        counterpart.Should().Be("11111111000111");
        samePerson.Should().BeFalse();
    }

    [Fact]
    public void Parties_OnMoneyComingIn_TheOtherPartyIsThePayer()
    {
        var (counterpart, _) = ImportRules.Parties(isDebit: false, payer: "22222222222", receiver: "00000000000");

        counterpart.Should().Be("22222222222");
    }

    [Fact]
    public void Parties_WithTheSameDocumentOnBothSides_IsTheSamePerson()
    {
        var (_, samePerson) = ImportRules.Parties(isDebit: true, payer: "00000000000", receiver: "000.000.000-00");

        samePerson.Should().BeTrue();
    }

    [Fact]
    public void Parties_WithoutDocuments_IsNeverTheSamePerson()
    {
        ImportRules.Parties(isDebit: true, payer: null, receiver: null).Should().Be(((string?)null, false));
    }

    [Fact]
    public void Description_IsADash_WhenPluggySendsNone()
    {
        ImportRules.Description("   ").Should().Be(ImportRules.MissingDescription);
        ImportRules.Description(null).Should().Be(ImportRules.MissingDescription);
    }

    [Fact]
    public void SignedAmount_RoundsToCents() =>
        ImportRules.SignedAmount(10.005m, isDebit: true).Should().Be(-10.01m);

    [Fact]
    public void Description_CollapsesSpacesAndCutsAtTheLimit()
    {
        ImportRules.Description("  PIX   ENVIADO  FULANO ").Should().Be("PIX ENVIADO FULANO");
        ImportRules.Description(new string('A', 300)).Should().HaveLength(Transaction.DescriptionMaxLength);
    }

    [Fact]
    public void HistoryStart_GoesBackTheChosenMonthsOrToTheEarliestDate()
    {
        var today = new DateOnly(2026, 12, 22);

        ImportRules.HistoryStart(today, 12).Should().Be(new DateOnly(2025, 12, 22));
        ImportRules.HistoryStart(today, null).Should().Be(Transaction.MinDate);
    }
}
