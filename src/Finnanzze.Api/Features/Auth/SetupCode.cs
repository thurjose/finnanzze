using System.Security.Cryptography;
using System.Text;

namespace Finnanzze.Api.Features.Auth;

/// <summary>
/// Code that only the person with access to the server knows, required to create the account.
/// It is kept in memory, so it changes on each start unless Setup:Code is configured.
/// </summary>
public sealed partial class SetupCode(IConfiguration configuration, ILogger<SetupCode> logger)
{
    // No 0, O, 1 or I, which are easy to mistake when copying from the log
    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const int GeneratedLength = 12;

    private readonly string? _configuredCode = configuration["Setup:Code"] is { Length: > 0 } code ? code : null;
    private readonly string _generatedCode = RandomNumberGenerator.GetString(Alphabet, GeneratedLength);
    private int _announced;

    /// <summary>Writes the generated code to the log, once. A configured code is already known, so it is never logged.</summary>
    public void Announce()
    {
        if (_configuredCode is null && Interlocked.Exchange(ref _announced, 1) == 0)
        {
            LogSetupCode(logger, _generatedCode);
        }
    }

    // The comparison takes the same time for any wrong code, so the time reveals nothing about it
    public bool Matches(string candidate) => CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(candidate.Trim()),
        Encoding.UTF8.GetBytes(_configuredCode ?? _generatedCode));

    [LoggerMessage(LogLevel.Warning, "No account yet. Use this setup code to create it: {SetupCode}")]
    private static partial void LogSetupCode(ILogger logger, string setupCode);
}
