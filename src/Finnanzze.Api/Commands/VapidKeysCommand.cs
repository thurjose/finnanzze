using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace Finnanzze.Api.Commands;

/// <summary>
/// Creates the pair of keys that signs the Web Push messages (VAPID). The browser keeps the public key when the
/// device subscribes, so a new pair stops every subscription: create it once per instance.
/// </summary>
public static class VapidKeysCommand
{
    public const string Name = "vapid-keys";

    public static async Task<int> RunAsync(TextWriter output)
    {
        // The standard asks for an ECDSA key on the P-256 curve
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = key.ExportParameters(includePrivateParameters: true);

        // The public key goes as an uncompressed point: 0x04, then X and Y
        byte[] publicKey = [0x04, .. parameters.Q.X!, .. parameters.Q.Y!];

        await output.WriteLineAsync($"WebPush:PublicKey={WebEncoders.Base64UrlEncode(publicKey)}");
        await output.WriteLineAsync($"WebPush:PrivateKey={WebEncoders.Base64UrlEncode(parameters.D!)}");
        return 0;
    }
}
