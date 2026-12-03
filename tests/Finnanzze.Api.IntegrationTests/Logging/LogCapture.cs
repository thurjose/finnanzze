using System.Collections.Concurrent;
using System.Globalization;
using Serilog.Core;
using Serilog.Events;

namespace Finnanzze.Api.IntegrationTests.Logging;

/// <summary>Keeps everything the API logs: the message, every property and the exception.</summary>
public sealed class LogCapture : ILogEventSink
{
    private readonly ConcurrentQueue<string> _entries = new();

    public string AllText => string.Join('\n', _entries);

    public void Clear() => _entries.Clear();

    public void Emit(LogEvent logEvent) => _entries.Enqueue(string.Join(
        ' ',
        logEvent.RenderMessage(CultureInfo.InvariantCulture),
        string.Join(' ', logEvent.Properties.Select(property => $"{property.Key}={property.Value}")),
        logEvent.Exception));
}
