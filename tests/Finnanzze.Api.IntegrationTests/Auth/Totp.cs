using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

namespace Finnanzze.Api.IntegrationTests.Auth;

/// <summary>Plays the authenticator app: calculates the current code from the secret (RFC 6238).</summary>
internal static class Totp
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string CurrentCode(string base32Secret)
    {
        Span<byte> step = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(step, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);

#pragma warning disable CA5350 // Authenticator apps use SHA-1, as the standard defines
        var hash = HMACSHA1.HashData(FromBase32(base32Secret), step);
#pragma warning restore CA5350

        var offset = hash[^1] & 0x0F;
        var number = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset)) & 0x7FFFFFFF;
        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    private static byte[] FromBase32(string text)
    {
        var bits = string.Concat(text.Select(
            character => Convert.ToString(Base32Alphabet.IndexOf(character, StringComparison.Ordinal), 2).PadLeft(5, '0')));
        return [.. bits.Chunk(8).Where(chunk => chunk.Length == 8).Select(chunk => Convert.ToByte(new string(chunk), 2))];
    }
}
