using System.Net;
using AwesomeAssertions;
using Finnanzze.Api.Features.Pluggy;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Pluggy;

public sealed class PluggyRetryHandlerTests : IDisposable
{
    private const string Route = "GET /items/1";

    private readonly FakePluggy _pluggy = new();
    private readonly List<TimeSpan> _waits = [];

    public void Dispose() => _pluggy.Dispose();

    private async Task<HttpStatusCode> SendAsync()
    {
        var handler = new PluggyRetryHandler((wait, _) =>
        {
            _waits.Add(wait);
            return Task.CompletedTask;
        })
        {
            InnerHandler = _pluggy,
        };

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.pluggy.ai") };
        using var response = await http.GetAsync(new Uri("/items/1", UriKind.Relative), TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    [Fact]
    public async Task Waits_what_Pluggy_asks_after_a_429()
    {
        _pluggy.On(Route, "{}", HttpStatusCode.TooManyRequests, retryAfter: TimeSpan.FromSeconds(60)).On(Route, "{}");

        (await SendAsync()).Should().Be(HttpStatusCode.OK);
        _waits.Should().Equal(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public async Task Waits_1_2_and_4_seconds_and_gives_up_after_3_retries()
    {
        _pluggy.On(Route, "{}", HttpStatusCode.BadGateway);

        (await SendAsync()).Should().Be(HttpStatusCode.BadGateway);
        _waits.Should().Equal(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4));
        _pluggy.Requests.Should().HaveCount(4);
    }

    [Fact]
    public async Task Never_waits_more_than_a_minute()
    {
        _pluggy.On(Route, "{}", HttpStatusCode.TooManyRequests, retryAfter: TimeSpan.FromMinutes(30)).On(Route, "{}");

        await SendAsync();

        _waits.Should().Equal(TimeSpan.FromSeconds(60));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Does_not_retry_a_mistake_that_would_fail_again(HttpStatusCode status)
    {
        _pluggy.On(Route, "{}", status);

        (await SendAsync()).Should().Be(status);
        _pluggy.Requests.Should().HaveCount(1);
    }

    [Fact]
    public async Task A_slow_answer_ends_as_a_timeout_that_the_sync_records()
    {
        var handler = new PluggyRetryHandler((_, _) => Task.CompletedTask, TimeSpan.FromMilliseconds(50))
        {
            InnerHandler = new SlowHandler(),
        };
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.pluggy.ai") };
        var cancellationToken = TestContext.Current.CancellationToken;

        var call = () => http.GetAsync(new Uri("/items/1", UriKind.Relative), cancellationToken);

        var thrown = await call.Should().ThrowAsync<OperationCanceledException>();
        BankImporter.FailureCode(thrown.Which, cancellationToken).Should().Be("TIMEOUT");
    }

    [Fact]
    public void Shutting_down_is_not_a_failure_of_Pluggy()
    {
        using var stopping = new CancellationTokenSource();
        stopping.Cancel();

        BankImporter.FailureCode(new OperationCanceledException(stopping.Token), stopping.Token).Should().BeNull();
    }

    [Fact]
    public void The_client_waits_for_every_attempt_and_every_wait() =>
        PluggyRetryHandler.TotalTimeout.Should().BeGreaterThan(
            (PluggyRetryHandler.AttemptTimeout * 4) + (TimeSpan.FromSeconds(60) * PluggyRetryHandler.MaxRetries));

    /// <summary>Never answers, as a Pluggy that hangs.</summary>
    private sealed class SlowHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
