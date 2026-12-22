using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.BillImport;

/// <summary>One line of a bill, with the sign of the app (D-103): a purchase is negative and a credit positive.</summary>
/// <param name="Date">The day of the purchase, with the year taken from the due date.</param>
/// <param name="Description">The text of the line, without the installment mark.</param>
/// <param name="Amount">The amount in reais, what the card charges.</param>
/// <param name="InstallmentNumber">The k of "( k/n )", or null when it is not an installment.</param>
/// <param name="InstallmentCount">The n of "( k/n )", or null when it is not an installment.</param>
/// <param name="IsForeign">True when the line also has an amount in dollars.</param>
public sealed record BillLine(
    DateOnly Date,
    string Description,
    decimal Amount,
    int? InstallmentNumber,
    int? InstallmentCount,
    bool IsForeign);

/// <summary>What a bill says: when it is due and its lines, in the order printed.</summary>
public sealed record ParsedBill(DateOnly DueDate, IReadOnlyList<BillLine> Lines)
{
    /// <summary>What the bill charges: the purchases minus the credits, positive like the printed total.</summary>
    public decimal Total => -Lines.Sum(line => line.Amount);
}

public static class BillImportErrors
{
    /// <summary>The file is larger than a bill can be.</summary>
    public static readonly DomainError TooLarge = new("bill_import.too_large");

    /// <summary>The file is not a PDF, or it is damaged.</summary>
    public static readonly DomainError InvalidFile = new("bill_import.invalid_file");

    /// <summary>The PDF has a password and none came.</summary>
    public static readonly DomainError PasswordRequired = new("bill_import.password_required");

    /// <summary>The password does not open the PDF.</summary>
    public static readonly DomainError WrongPassword = new("bill_import.wrong_password");

    /// <summary>The PDF has no text, such as the picture of a bill the phone app exports (D-116).</summary>
    public static readonly DomainError NoText = new("bill_import.no_text");

    /// <summary>The text is not the layout of a Bradesco bill: no due date or no table of transactions.</summary>
    public static readonly DomainError UnknownLayout = new("bill_import.unknown_layout");

    /// <summary>The lines sent to confirm are not valid: an empty description, a zero amount or a wrong installment.</summary>
    public static readonly DomainError InvalidLines = new("bill_import.invalid_lines");
}

/// <summary>
/// The id each line gets as an imported transaction (D-116). It comes from what the line says and from how many equal
/// lines came before it, so importing the same bill again finds the same ids and duplicates nothing.
/// </summary>
public static class BillLineKeys
{
    public const string Prefix = "bill-";

    /// <returns>The ids, in the order of the lines.</returns>
    public static IReadOnlyList<string> For(IReadOnlyList<BillLine> lines)
    {
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var keys = new List<string>(lines.Count);

        foreach (var line in lines)
        {
            var content = string.Create(
                CultureInfo.InvariantCulture,
                $"{line.Date:yyyy-MM-dd}|{line.Amount:0.00}|{line.Description.ToUpperInvariant()}|{line.InstallmentNumber}/{line.InstallmentCount}");
            var occurrence = seen.GetValueOrDefault(content);
            seen[content] = occurrence + 1;

            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{content}|{occurrence}"));

            // 40 hex characters keep the id well under the 64 of the column and make a clash impossible in practice
            keys.Add(Prefix + Convert.ToHexStringLower(hash)[..40]);
        }

        return keys;
    }
}
