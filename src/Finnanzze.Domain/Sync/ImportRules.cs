using Finnanzze.Domain.Transactions;

namespace Finnanzze.Domain.Sync;

/// <summary>
/// How a transaction from Pluggy becomes a transaction of the app. The rules come from the real data seen in
/// step 2 (D-111), and none of them knows about HTTP or JSON.
/// </summary>
public static class ImportRules
{
    /// <summary>
    /// The sign of the app (D-103): money in is positive. Pluggy's sign is the opposite on credit cards, so the
    /// direction comes from the DEBIT or CREDIT type, which means the same on every kind of account.
    /// </summary>
    /// <remarks>Rounded to cents, the most the app keeps (D-043), so a value with more places is not left out.</remarks>
    public static decimal SignedAmount(decimal amount, bool isDebit)
    {
        var cents = Math.Round(Math.Abs(amount), 2, MidpointRounding.AwayFromZero);
        return isDebit ? -cents : cents;
    }

    /// <summary>
    /// The day in São Paulo (D-044). Bank transactions carry the real time, so a Pix at 22:19 in São Paulo
    /// arrives at 01:19 UTC of the next day and must be converted. A value at exactly midnight UTC is a plain date,
    /// such as the due date of a bill, and converting it would move it to the day before.
    /// </summary>
    public static DateOnly LocalDate(DateTimeOffset value, TimeZoneInfo saoPaulo)
    {
        var utc = value.UtcDateTime;
        return utc.TimeOfDay == TimeSpan.Zero
            ? DateOnly.FromDateTime(utc)
            : DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, saoPaulo));
    }

    /// <summary>
    /// The document of the other party (who received a payment, or who sent the money that came in), and whether
    /// both sides have the same document, which marks a transfer between own accounts (D-111, D-113).
    /// </summary>
    public static (string? Counterpart, bool SamePerson) Parties(bool isDebit, string? payer, string? receiver)
    {
        var (other, own) = isDebit ? (receiver, payer) : (payer, receiver);
        var counterpart = OnlyDigits(other);
        return (counterpart, counterpart is not null && counterpart == OnlyDigits(own));
    }

    /// <summary>Shown for a transaction that comes without a description, which the app does not accept empty.</summary>
    public const string MissingDescription = "—";

    /// <summary>Pluggy descriptions are long and padded with spaces; the app keeps up to its own limit.</summary>
    public static string Description(string? description)
    {
        var single = string.Join(' ', (description ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (single.Length == 0)
        {
            return MissingDescription;
        }

        return single.Length > Transaction.DescriptionMaxLength ? single[..Transaction.DescriptionMaxLength] : single;
    }

    /// <summary>First day of the history (D-113): a number of months back, or everything Pluggy has.</summary>
    public static DateOnly HistoryStart(DateOnly today, int? months) =>
        months is { } count ? today.AddMonths(-count) : Transaction.MinDate;

    private static string? OnlyDigits(string? document)
    {
        var digits = document is null ? "" : new string([.. document.Where(char.IsAsciiDigit)]);
        return digits.Length == 0 ? null : digits;
    }
}
