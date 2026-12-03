namespace Finnanzze.Api.Common;

/// <summary>Codes of the errors that do not come from a domain rule.</summary>
public static class ProblemCodes
{
    /// <summary>Name of the ProblemDetails field that carries the code.</summary>
    public const string Extension = "code";

    public const string ValidationFailed = "request.validation_failed";
    public const string Malformed = "request.malformed";
    public const string InvalidAntiforgery = "request.invalid_antiforgery";
    public const string TooMany = "request.too_many";
    public const string Unauthenticated = "auth.unauthenticated";
    public const string Unexpected = "server.unexpected";
}
