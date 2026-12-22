using System.Globalization;
using System.Text;

namespace Finnanzze.Domain.Rules;

/// <summary>
/// Brings a text to the form the rules compare: without accents, in upper case and with single spaces, so that
/// "Padaria  São João" and "PADARIA SAO JOAO" are the same.
/// </summary>
public static class RuleText
{
    public static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);

        // Starts as if after a space, so the spaces at the start are dropped
        var afterSpace = true;

        // FormD splits a letter from its accent ("ã" becomes "a" plus a combining tilde), and the accent is dropped
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                if (!afterSpace)
                {
                    builder.Append(' ');
                }

                afterSpace = true;
                continue;
            }

            builder.Append(char.ToUpperInvariant(character));
            afterSpace = false;
        }

        return builder.ToString().TrimEnd();
    }
}
