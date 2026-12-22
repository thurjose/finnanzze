using System.Threading.Channels;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>
/// The short line between the webhook, which must answer Pluggy within 10 seconds (D-060), and the consumer that
/// syncs. It lives in memory: a notice lost in a restart is caught by the sync of every 6 hours.
/// </summary>
public sealed class WebhookInbox
{
    /// <summary>Far more than an instance needs: Meu Pluggy allows 5 connections, and repeated ids are merged.</summary>
    public const int Capacity = 100;

    private readonly Channel<string> _channel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(Capacity) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    public ChannelReader<string> Reader => _channel.Reader;

    /// <returns>False when the line is full, so the webhook asks Pluggy to send it again later.</returns>
    public bool TryEnqueue(string itemId) => _channel.Writer.TryWrite(itemId);
}
