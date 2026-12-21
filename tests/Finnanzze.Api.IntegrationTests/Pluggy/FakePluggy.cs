using System.Net;
using System.Text;

namespace Finnanzze.Api.IntegrationTests.Pluggy;

/// <summary>
/// Stands in for the Pluggy API (D-077): each route answers with a sample file or a status, in order, and every
/// request is recorded so the tests can check what was sent.
/// </summary>
public sealed class FakePluggy : HttpMessageHandler
{
    private readonly Dictionary<string, Queue<Func<HttpResponseMessage>>> _routes = new(StringComparer.Ordinal);

    public List<(string Route, string? ApiKey, string? Body)> Requests { get; } = [];

    public static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Pluggy", "Samples", name));

    /// <summary>Forgets the answers and the requests, between tests that share the API.</summary>
    public void Reset()
    {
        _routes.Clear();
        Requests.Clear();
    }

    /// <summary>
    /// The route is the method and the path with its query, as in "GET /items/1". A route ending in * matches
    /// any address that starts with it, for queries that carry today's date.
    /// </summary>
    public FakePluggy On(string route, string json, HttpStatusCode status = HttpStatusCode.OK, TimeSpan? retryAfter = null)
    {
        if (!_routes.TryGetValue(route, out var answers))
        {
            answers = new Queue<Func<HttpResponseMessage>>();
            _routes[route] = answers;
        }

        answers.Enqueue(() =>
        {
            var response = new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            if (retryAfter is { } wait)
            {
                response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(wait);
            }

            return response;
        });
        return this;
    }

    public FakePluggy OnAuth(string apiKey = "key-1") => On("POST /auth", $$"""{"apiKey":"{{apiKey}}"}""");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var route = $"{request.Method} {request.RequestUri!.PathAndQuery}";
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((route, request.Headers.TryGetValues("X-API-KEY", out var keys) ? keys.Single() : null, body));

        // The last answer of a route repeats, so a test only lists what changes
        var answers = _routes.TryGetValue(route, out var exact) ? exact
            : _routes.FirstOrDefault(pair => pair.Key.EndsWith('*') && route.StartsWith(pair.Key[..^1], StringComparison.Ordinal)).Value;
        return answers is { Count: > 0 }
            ? (answers.Count > 1 ? answers.Dequeue() : answers.Peek())()
            : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent($"no fake answer for {route}") };
    }
}
