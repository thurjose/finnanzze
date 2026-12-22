using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Sync;

namespace Finnanzze.Domain.BillImport;

/// <summary>
/// Reads the bill of a Bradesco card from the words of its PDF, with the layout the probe showed (D-116): a table
/// under "Data | Lançamentos | ... | Valor (US$) | Cotação (US$) | Valor (R$)", where the day sits just above a line
/// and the month just below it, only on the first purchase of each day.
/// </summary>
public static partial class BradescoBillReader
{
    // Words whose baselines differ by up to this many points are on the same line
    private const double SameLine = 2.5;

    // The day prints about 6 points above the line it belongs to, and the month about 6 below
    private const double DateReach = 10;

    // The amount columns start a little before their headers, as the numbers are aligned to the right
    private const double ColumnSlack = 15;

    private static readonly string[] Months = ["JAN", "FEV", "MAR", "ABR", "MAI", "JUN", "JUL", "AGO", "SET", "OUT", "NOV", "DEZ"];

    public static Result<ParsedBill> Read(IReadOnlyList<BillWord> words)
    {
        if (words.Count == 0)
        {
            return Result.Failure<ParsedBill>(BillImportErrors.NoText);
        }

        var lines = Lines(words);
        if (DueDate(lines) is not { } dueDate || Header.Find(lines) is not { } header)
        {
            return Result.Failure<ParsedBill>(BillImportErrors.UnknownLayout);
        }

        var body = lines.Where(header.HoldsLine).TakeWhile(line => Normalize(line.Words[0].Text) != "TAXAS").ToList();
        var days = Tokens(body, header, text => text.Length <= 2 && text.All(char.IsAsciiDigit));
        var months = Tokens(body, header, text => Months.Contains(Normalize(text)));

        var parsed = new List<BillLine>();
        int? day = null;
        int? month = null;
        foreach (var line in body)
        {
            if (line.Words.LastOrDefault(word => word.Left >= header.AmountLeft && AmountPattern().IsMatch(word.Text)) is not { } amount)
            {
                continue;
            }

            // A line without its own day and month is one more purchase of the day above it
            day = Near(days, line, above: true) is { } ownDay ? int.Parse(ownDay, CultureInfo.InvariantCulture) : day;
            month = Near(months, line, above: false) is { } ownMonth ? Array.IndexOf(Months, Normalize(ownMonth)) + 1 : month;
            if (day is null || month is null || PurchaseDate(day.Value, month.Value, dueDate) is not { } date)
            {
                return Result.Failure<ParsedBill>(BillImportErrors.UnknownLayout);
            }

            var text = string.Join(' ', line.Words.Where(word => word.Left >= header.DescriptionLeft && word.Right <= header.DescriptionRight).Select(word => word.Text));
            var (description, number, count) = Installment(text);
            var isForeign = line.Words.Any(word => word.Left >= header.ForeignLeft && word.Right < header.AmountLeft
                && NumberPattern().IsMatch(word.Text));

            parsed.Add(new BillLine(date, ImportRules.Description(description), ToAmount(amount.Text), number, count, isForeign));
        }

        // A bill with the table and no line is a month without purchases, not an error
        return Result.Success(new ParsedBill(dueDate, parsed));
    }

    /// <summary>"1.234,56" is a purchase, negative in the app; "-45,90" is a credit, positive (D-116).</summary>
    private static decimal ToAmount(string text)
    {
        var isCredit = text.StartsWith('-');
        var value = decimal.Parse(text.TrimStart('-').Replace(".", "", StringComparison.Ordinal).Replace(',', '.'), CultureInfo.InvariantCulture);
        return isCredit ? value : -value;
    }

    /// <summary>
    /// The bill has no year: it is the year of the due date, or the one before for a month after it, such as a
    /// purchase in December on a bill due in January. An installment bought a year ago would land after the due
    /// date, so it goes back a year too.
    /// </summary>
    private static DateOnly? PurchaseDate(int day, int month, DateOnly dueDate)
    {
        var year = month <= dueDate.Month ? dueDate.Year : dueDate.Year - 1;
        if (day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return null;
        }

        var date = new DateOnly(year, month, day);
        return date > dueDate ? date.AddYears(-1) : date;
    }

    private static (string Description, int? Number, int? Count) Installment(string text)
    {
        var match = InstallmentPattern().Match(text);
        if (!match.Success)
        {
            return (text, null, null);
        }

        var number = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var count = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);

        // Only a sensible "k of n" is an installment; anything else stays in the description
        return number >= 1 && count >= 2 && number <= count
            ? (text[..match.Index].TrimEnd(), number, count)
            : (text, null, null);
    }

    private static DateOnly? DueDate(IReadOnlyList<Line> lines)
    {
        foreach (var line in lines)
        {
            var index = line.Words.FindIndex(word => Normalize(word.Text) == "VENCIMENTO");
            if (index >= 0 && line.Words.Skip(index + 1).FirstOrDefault(word => DatePattern().IsMatch(word.Text)) is { } found
                && DateOnly.TryParseExact(found.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date;
            }
        }

        return null;
    }

    /// <summary>The day or month of the date column, which print on lines of their own.</summary>
    private static List<BillWord> Tokens(IEnumerable<Line> body, Header header, Func<string, bool> isToken) =>
        [.. body.SelectMany(line => line.Words).Where(word => word.Right <= header.DescriptionLeft && isToken(word.Text))];

    private static string? Near(List<BillWord> tokens, Line line, bool above) => tokens
        .Where(token => token.Page == line.Page
            && (above
                ? token.Bottom > line.Bottom && token.Bottom - line.Bottom <= DateReach
                : token.Bottom < line.Bottom && line.Bottom - token.Bottom <= DateReach))
        .Select(token => token.Text)
        .FirstOrDefault();

    /// <summary>The words in reading order, grouped by baseline: page by page, top to bottom, left to right.</summary>
    private static List<Line> Lines(IReadOnlyList<BillWord> words)
    {
        var lines = new List<Line>();
        foreach (var word in words.OrderBy(word => word.Page).ThenByDescending(word => word.Bottom))
        {
            var last = lines.Count > 0 ? lines[^1] : null;
            if (last is not null && last.Page == word.Page && last.Bottom - word.Bottom <= SameLine)
            {
                last.Words.Add(word);
            }
            else
            {
                lines.Add(new Line(word.Page, word.Bottom, [word]));
            }
        }

        lines.ForEach(line => line.Words.Sort((first, second) => first.Left.CompareTo(second.Left)));
        return lines;
    }

    /// <summary>Upper case, no accents and no trailing colon, so "Lançamentos" and "vencimento:" are found.</summary>
    private static string Normalize(string text)
    {
        var decomposed = text.TrimEnd(':').ToUpperInvariant().Normalize(NormalizationForm.FormD);
        return new string([.. decomposed.Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)]);
    }

    [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})*,\d{2}$")]
    private static partial Regex AmountPattern();

    // The dollar amount and the exchange rate, which may have more decimal places
    [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})*,\d{2,4}$")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"^\d{2}/\d{2}/\d{4}$")]
    private static partial Regex DatePattern();

    [GeneratedRegex(@"\(\s*(\d{1,2})\s*/\s*(\d{1,2})\s*\)\s*$")]
    private static partial Regex InstallmentPattern();

    private sealed record Line(int Page, double Bottom, List<BillWord> Words);

    /// <summary>Where the columns of the table are, from the words of its header.</summary>
    private sealed record Header(int Page, double Bottom, double DescriptionLeft, double DescriptionRight, double ForeignLeft, double AmountLeft)
    {
        /// <summary>Lines of the table: below the header on its page, and every line of the pages after it.</summary>
        public bool HoldsLine(Line line) => line.Page > Page || (line.Page == Page && line.Bottom < Bottom - SameLine);

        public static Header? Find(IReadOnlyList<Line> lines)
        {
            foreach (var line in lines)
            {
                var names = line.Words.ConvertAll(word => Normalize(word.Text));
                var description = names.IndexOf("LANCAMENTOS");
                var values = Enumerable.Range(0, names.Count).Where(index => names[index] == "VALOR").ToList();
                if (!names.Contains("DATA") || description < 0 || values.Count == 0)
                {
                    continue;
                }

                // The amount in reais is the last "Valor"; the one in dollars, when there is one, the first
                var amount = line.Words[values[^1]];
                var foreign = values.Count > 1 ? line.Words[values[0]] : amount;

                // A column between the description and the amounts, such as the city, ends the description
                var next = line.Words.Skip(description + 1).FirstOrDefault(word => word.Left > line.Words[description].Right + 20);
                var descriptionRight = Math.Min(next?.Left ?? foreign.Left, foreign.Left) - 5;

                return new Header(
                    line.Page,
                    line.Bottom,
                    line.Words[description].Left,
                    descriptionRight,
                    foreign.Left - ColumnSlack,
                    amount.Left - ColumnSlack);
            }

            return null;
        }
    }
}
