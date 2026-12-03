using Finnanzze.Api.Features.Notifications;

namespace Finnanzze.Api.IntegrationTests;

/// <summary>Keeps the emails instead of sending them, so the tests can read the text and the links.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    private readonly List<(string Recipient, OutgoingMessage Message)> _sent = [];

    public bool IsAvailable { get; set; } = true;

    public IReadOnlyList<(string Recipient, OutgoingMessage Message)> Sent
    {
        get
        {
            lock (_sent)
            {
                return [.. _sent];
            }
        }
    }

    public Task SendAsync(string recipient, OutgoingMessage message, CancellationToken cancellationToken)
    {
        lock (_sent)
        {
            _sent.Add((recipient, message));
        }

        return Task.CompletedTask;
    }

    public void Reset()
    {
        IsAvailable = true;

        lock (_sent)
        {
            _sent.Clear();
        }
    }
}

/// <summary>Answers like a push service would, without leaving the machine.</summary>
public sealed class FakePushSender : IPushSender
{
    private readonly List<(string Endpoint, OutgoingMessage Message)> _sent = [];

    public bool IsAvailable { get; set; } = true;

    public string? PublicKey => IsAvailable ? "test-public-key" : null;

    /// <summary>Endpoints whose browser dropped the subscription.</summary>
    public HashSet<string> Gone { get; } = [];

    public IReadOnlyList<(string Endpoint, OutgoingMessage Message)> Sent
    {
        get
        {
            lock (_sent)
            {
                return [.. _sent];
            }
        }
    }

    public Task<PushResult> SendAsync(
        Api.Features.Notifications.PushSubscription subscription, OutgoingMessage message, CancellationToken cancellationToken)
    {
        if (Gone.Contains(subscription.Endpoint))
        {
            return Task.FromResult(PushResult.Gone);
        }

        lock (_sent)
        {
            _sent.Add((subscription.Endpoint, message));
        }

        return Task.FromResult(PushResult.Sent);
    }

    public void Reset()
    {
        IsAvailable = true;
        Gone.Clear();

        lock (_sent)
        {
            _sent.Clear();
        }
    }
}
