using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Checks the X-Pluggy-Signature header, as the Pluggy webhook security guide describes it: "t=&lt;unix seconds&gt;,
/// v1=&lt;hex&gt;", where v1 is the HMAC-SHA256, keyed with the whole secret in UTF-8, of "&lt;t&gt;." followed by the
/// raw body. It is the only check that proves the body came from Pluggy unchanged.
/// </summary>
public static class WebhookSignature
{
    public const string HeaderName = "X-Pluggy-Signature";

    /// <summary>A signature older or newer than this is refused, so a captured request cannot be replayed later.</summary>
    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    private const int DigestHexLength = 64;

    public static bool IsValid(string? header, ReadOnlySpan<byte> body, string secret, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(header))
        {
            return false;
        }

        string? timestamp = null;
        var digests = new List<byte[]>();

        foreach (var part in header.Split(',', StringSplitOptions.TrimEntries))
        {
            var separator = part.IndexOf('=', StringComparison.Ordinal);
            if (separator <= 0)
            {
                return false;
            }

            var (key, value) = (part[..separator], part[(separator + 1)..]);
            if (key == "t")
            {
                timestamp = value;
            }
            else if (key == "v1" && IsLowerHex(value))
            {
                digests.Add(Convert.FromHexString(value));
            }
        }

        if (digests.Count == 0
            || timestamp is null
            || timestamp.Length is 0 or > 12
            || !timestamp.All(char.IsAsciiDigit)
            || !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || (now - DateTimeOffset.FromUnixTimeSeconds(seconds)).Duration() > Tolerance)
        {
            return false;
        }

        var expected = Compute(timestamp, body, secret);

        // Constant time, so the time of the answer never tells how many bytes were right
        var valid = false;
        foreach (var digest in digests)
        {
            valid |= CryptographicOperations.FixedTimeEquals(expected, digest);
        }

        return valid;
    }

    private static byte[] Compute(string timestamp, ReadOnlySpan<byte> body, string secret)
    {
        var prefix = Encoding.UTF8.GetBytes($"{timestamp}.");
        var signed = new byte[prefix.Length + body.Length];
        prefix.CopyTo(signed, 0);
        body.CopyTo(signed.AsSpan(prefix.Length));

        return HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed);
    }

    private static bool IsLowerHex(string value) =>
        value.Length == DigestHexLength && value.All(character => char.IsAsciiDigit(character) || character is >= 'a' and <= 'f');
}
