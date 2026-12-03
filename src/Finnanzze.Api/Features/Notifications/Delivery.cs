using System.Net;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>A notice ready to leave the app, already in the language of the user.</summary>
/// <param name="Title">First line of the push notification, and subject of the email.</param>
/// <param name="Body">The rest of the text.</param>
/// <param name="Url">Where a click on it leads, relative to the app.</param>
public sealed record OutgoingMessage(string Title, string Body, string Url = "/");

/// <summary>SMTP server, from environment variables in production (D-054, D-070). Without a host, there is no email.</summary>
public sealed class EmailOptions
{
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }

    /// <summary>Address of the app for the links in the emails, such as https://finnanzze.example.</summary>
    public string? AppUrl { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host)
        && !string.IsNullOrWhiteSpace(From)
        && !string.IsNullOrWhiteSpace(AppUrl);
}

/// <summary>The VAPID keys identify this server to the push services of the browsers (D-070).</summary>
public sealed class WebPushOptions
{
    public string? PublicKey { get; set; }

    public string? PrivateKey { get; set; }

    /// <summary>A mailto: or https: address the push services can use to reach whoever runs the instance.</summary>
    public string? Subject { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(PublicKey)
        && !string.IsNullOrWhiteSpace(PrivateKey)
        && !string.IsNullOrWhiteSpace(Subject);
}

public interface IEmailSender
{
    bool IsAvailable { get; }

    Task SendAsync(string recipient, OutgoingMessage message, CancellationToken cancellationToken);
}

public enum PushResult
{
    Sent = 1,

    /// <summary>The browser dropped the subscription, so it can be deleted.</summary>
    Gone = 2,
    Failed = 3,
}

public interface IPushSender
{
    bool IsAvailable { get; }

    string? PublicKey { get; }

    Task<PushResult> SendAsync(PushSubscription subscription, OutgoingMessage message, CancellationToken cancellationToken);
}

public sealed class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    private readonly EmailOptions _options = options.Value;

    public bool IsAvailable => _options.IsConfigured;

    public async Task SendAsync(string recipient, OutgoingMessage message, CancellationToken cancellationToken)
    {
        var link = new Uri(new Uri(_options.AppUrl!), message.Url);
        var email = new MimeMessage { Subject = message.Title };
        email.From.Add(MailboxAddress.Parse(_options.From!));
        email.To.Add(MailboxAddress.Parse(recipient));

        // Plain text: nothing to render wrong, and no images that track who opened the email
        email.Body = new TextPart("plain") { Text = $"{message.Body}\n\n{link}\n\nFinnanzze" };

        // A slow server must not hold the request that triggered the notice for long
        using var client = new SmtpClient { Timeout = (int)TimeSpan.FromSeconds(10).TotalMilliseconds };

        // Auto uses TLS from the start on port 465 and upgrades with STARTTLS when the server offers it
        await client.ConnectAsync(_options.Host!, _options.Port, SecureSocketOptions.Auto, cancellationToken);

        if (!string.IsNullOrEmpty(_options.UserName))
        {
            await client.AuthenticateAsync(_options.UserName, _options.Password ?? "", cancellationToken);
        }

        await client.SendAsync(new SendRequest(email), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}

public sealed class WebPushSender(IOptions<WebPushOptions> options, HttpClient httpClient) : IPushSender
{
    private readonly WebPushOptions _options = options.Value;

    public bool IsAvailable => _options.IsConfigured;

    public string? PublicKey => IsAvailable ? _options.PublicKey : null;

    public async Task<PushResult> SendAsync(
        PushSubscription subscription, OutgoingMessage message, CancellationToken cancellationToken)
    {
        var client = new PushServiceClient(httpClient)
        {
            DefaultAuthentication = new VapidAuthentication(_options.PublicKey, _options.PrivateKey)
            {
                Subject = _options.Subject,
            },
        };

        var target = new Lib.Net.Http.WebPush.PushSubscription { Endpoint = subscription.Endpoint };
        target.SetKey(PushEncryptionKeyName.P256DH, subscription.P256dh);
        target.SetKey(PushEncryptionKeyName.Auth, subscription.Auth);

        // The service worker reads this JSON and shows the notification (web/public/sw.js)
        var payload = System.Text.Json.JsonSerializer.Serialize(
            new { title = message.Title, body = message.Body, url = message.Url });

        try
        {
            // A notice older than a day is no longer useful
            await client.RequestPushMessageDeliveryAsync(
                target, new PushMessage(payload) { TimeToLive = (int)TimeSpan.FromDays(1).TotalSeconds }, cancellationToken);
            return PushResult.Sent;
        }
        catch (PushServiceClientException exception)
            when (exception.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
        {
            return PushResult.Gone;
        }
    }
}
