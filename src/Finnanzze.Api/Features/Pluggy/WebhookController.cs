using System.Text.Json;
using Finnanzze.Api.Common;
using Finnanzze.Domain.Sync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// Receives the notices of Pluggy (D-060, D-113). Pluggy wants a 2xx within 10 seconds, so the endpoint only checks
/// the signature, reads the item and puts it in the queue; the sync runs later, in <see cref="WebhookConsumer"/>.
/// Pluggy calls it from its own servers, with no session or antiforgery cookie: the signature is the proof.
/// </summary>
[Route("api/pluggy/webhook")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[EnableRateLimiting(PluggyWebhookServiceCollectionExtensions.RateLimit)]
public sealed partial class WebhookController(
    WebhookInbox inbox, IOptions<WebhookOptions> webhookOptions, IOptions<PluggyOptions> pluggyOptions,
    TimeProvider timeProvider, ILogger<WebhookController> logger) : ApiController
{
    public const string InvalidSignatureCode = "webhook.invalid_signature";

    /// <summary>A notice is a few hundred bytes. The limit keeps an anonymous caller from filling the memory.</summary>
    public const int MaxBodyBytes = 64 * 1024;

    /// <summary>The events that bring news of an item (D-060). Every other one is accepted and ignored.</summary>
    private static readonly HashSet<string> SyncEvents = new(StringComparer.Ordinal)
    {
        "item/updated",
        "item/error",
        "transactions/created",
        "transactions/updated",
        "transactions/deleted",
    };

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        // Without a secret nobody could prove to be Pluggy, so the webhook does not exist
        if (!webhookOptions.Value.IsEnabled)
        {
            return NotFound();
        }

        var secret = webhookOptions.Value.WebhookSecret!;

        // The signature covers the exact bytes sent, so the body is read raw, before any JSON parsing
        var body = await ReadBodyAsync(cancellationToken);
        if (body is null)
        {
            return Problem(statusCode: StatusCodes.Status413PayloadTooLarge);
        }

        if (!WebhookSignature.IsValid(Request.Headers[WebhookSignature.HeaderName], body, secret, timeProvider.GetUtcNow()))
        {
            // 401 is not retried by Pluggy, which is right: a wrong signature does not get better
            LogRefused(logger);
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?> { [ProblemCodes.Extension] = InvalidSignatureCode });
        }

        if (Read(body) is not { } notice)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { [ProblemCodes.Extension] = ProblemCodes.Malformed });
        }

        // The guide asks to ignore the notices of another application, as D-060 decided
        if (!string.Equals(notice.ClientId, pluggyOptions.Value.ClientId, StringComparison.Ordinal))
        {
            LogOtherClient(logger);
            return Accepted();
        }

        if (notice.Event is null || !SyncEvents.Contains(notice.Event))
        {
            LogIgnored(logger);
            return Accepted();
        }

        if (notice.ItemId is not { Length: > 0 and <= BankConnection.ItemIdMaxLength } itemId)
        {
            LogIgnored(logger);
            return Accepted();
        }

        if (!inbox.TryEnqueue(itemId))
        {
            // 503 is retried by Pluggy in about 15 minutes, when the line has emptied
            LogQueueFull(logger);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        LogQueued(logger, notice.Event);
        return Accepted();
    }

    /// <returns>The body, or null when it is larger than the limit.</returns>
    private async Task<byte[]?> ReadBodyAsync(CancellationToken cancellationToken)
    {
        if (Request.ContentLength > MaxBodyBytes)
        {
            return null;
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[8 * 1024];
        int read;
        while ((read = await Request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxBodyBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    /// <summary>Only the fields used. The payload is a signal: the data itself is read again from the API.</summary>
    private static Notice? Read(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            return new Notice(
                Text(document.RootElement, "event"), Text(document.RootElement, "itemId"), Text(document.RootElement, "clientId"));
        }
        catch (JsonException)
        {
            return null;
        }

        static string? Text(JsonElement root, string name) =>
            root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private sealed record Notice(string? Event, string? ItemId, string? ClientId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A Pluggy webhook was refused: missing or wrong signature")]
    private static partial void LogRefused(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A Pluggy webhook of another application was ignored")]
    private static partial void LogOtherClient(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "A Pluggy webhook without news of an item was ignored")]
    private static partial void LogIgnored(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A Pluggy webhook was refused: the queue is full")]
    private static partial void LogQueueFull(ILogger logger);

    // The event name is one of the fixed names above, never a value of the user
    [LoggerMessage(Level = LogLevel.Information, Message = "A Pluggy webhook {Event} was queued")]
    private static partial void LogQueued(ILogger logger, string @event);
}
