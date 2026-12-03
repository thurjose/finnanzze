using System.Globalization;
using System.Text.RegularExpressions;
using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.QuickText;

/// <summary>The amount is already signed, like the amount of a transaction.</summary>
public sealed record QuickTextEntry(decimal Amount, string Description);

/// <summary>Reads texts such as "ifood 48,90". It is an expense unless the amount has a plus sign.</summary>
public static partial class QuickTextParser
{
    // Above this the number is not a price, and it could overflow the column
    private const decimal MaxAmount = 999_999_999_999.99m;

    public static Result<QuickTextEntry> Parse(string text)
    {
        var candidates = AmountPattern().Matches(text);

        // "2 pizzas 89,90": the number with cents is the price. Without cents, people write the price last.
        var match = candidates.LastOrDefault(candidate => candidate.Groups["cents"].Success) ?? candidates.LastOrDefault();

        if (match is null || !TryReadAmount(match, out var amount))
        {
            return Result.Failure<QuickTextEntry>(QuickTextErrors.NoAmount);
        }

        var description = WhitespacePattern().Replace(text.Remove(match.Index, match.Length), " ").Trim();

        return description.Length == 0
            ? Result.Failure<QuickTextEntry>(QuickTextErrors.NoDescription)
            : Result.Success(new QuickTextEntry(match.Groups["sign"].Value == "+" ? amount : -amount, description));
    }

    private static bool TryReadAmount(Match match, out decimal amount)
    {
        var whole = match.Groups["whole"].Value.Replace(".", string.Empty, StringComparison.Ordinal);
        var cents = match.Groups["cents"].Value.PadRight(2, '0');

        return decimal.TryParse($"{whole}.{cents}", NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)
            && amount is > 0 and <= MaxAmount;
    }

    // Sign and R$ are optional. The whole part accepts 1.234 or 1234, and the cents come after a comma or a dot.
    // The limits around it keep numbers glued to letters, such as "loja99", out.
    [GeneratedRegex(
        @"(?<![\w.,])(?<sign>[+-])?\s*(?:R\$\s*)?(?<whole>[0-9]{1,3}(?:\.[0-9]{3})+|[0-9]+)(?:[,.](?<cents>[0-9]{1,2}))?(?![\w]|[.,][0-9])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 200)]
    private static partial Regex AmountPattern();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex WhitespacePattern();
}
