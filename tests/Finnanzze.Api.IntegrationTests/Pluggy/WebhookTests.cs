using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using AwesomeAssertions;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Pluggy;

public sealed class WebhookTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/pluggy/webhook";
    private const string ItemId = "0b8f9f5e-1111-4c1a-9d0e-000000000001";
    private const string Marker = "PRIVATE-MARKER";

    /// <summary>The waits of the consumer, far longer than the 1 second it merges notices in these tests.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(2);

    private readonly HttpClient _pluggy = factory
        .WithWebHostBuilder(builder => builder.UseSetting("Pluggy:WebhookCoalesceDelay", "00:00:01"))
        .CreateClient();

    private FakePluggy Pluggy => Factory.Pluggy;

    [Fact]
    public async Task A_signed_notice_is_accepted_at_once_and_the_consumer_syncs_the_connection()
    {
        await AddConnectionAsync(ItemId);
        AnswerWithSamples(ItemId);

        using var response = await PostAsync(Notice("item/updated", ItemId));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var run = (await WaitForRunsAsync(1)).Single();
        run.Trigger.Should().Be(SyncTrigger.Webhook);
        run.ErrorCode.Should().BeNull();
        var connection = await WithDbAsync(db => db.BankConnections.SingleAsync(CancellationToken));
        connection.Status.Should().Be("UPDATED");
        connection.LastSyncedAt.Should().NotBeNull();
        (await WithDbAsync(db => db.ExternalAccounts.CountAsync(CancellationToken))).Should().Be(2);
    }

    [Fact]
    public async Task The_notices_of_the_same_refresh_become_one_sync()
    {
        await AddConnectionAsync(ItemId);
        AnswerWithSamples(ItemId);

        using var updated = await PostAsync(Notice("item/updated", ItemId));
        using var created = await PostAsync(Notice("transactions/created", ItemId));
        using var deleted = await PostAsync(Notice("transactions/deleted", ItemId));

        new[] { updated, created, deleted }.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.Accepted);
        await WaitForRunsAsync(1);
        await Task.Delay(Quiet, CancellationToken);
        (await WithDbAsync(db => db.SyncRuns.CountAsync(CancellationToken))).Should().Be(1);
    }

    [Fact]
    public async Task A_failed_item_does_not_stop_the_consumer()
    {
        Factory.Logs.Clear();
        await AddConnectionAsync("item-broken");
        await AddConnectionAsync(ItemId);
        AnswerWithSamples(ItemId);
        Pluggy.On("GET /items/item-broken", "this is not JSON");

        using var broken = await PostAsync(Notice("item/error", "item-broken"));
        await WaitUntilAsync(() => Task.FromResult(Factory.Logs.AllText.Contains("The Pluggy webhook sync failed", StringComparison.Ordinal)));
        using var working = await PostAsync(Notice("item/updated", ItemId));

        var run = (await WaitForRunsAsync(1)).Single();
        run.ErrorCode.Should().BeNull();
    }

    [Fact]
    public async Task A_missing_wrong_or_old_signature_is_refused()
    {
        // An item no other test uses: the one accepted at the end is still synced after this test ends
        var body = Notice("item/updated", "item-of-the-signature-test");
        var now = DateTimeOffset.UtcNow;

        using var missing = await PostAsync(body, signature: null);
        using var wrongSecret = await PostAsync(body, Sign(body, now, "whsec_" + new string('0', 64)));
        using var old = await PostAsync(body, Sign(body, now.AddMinutes(-6)));
        using var future = await PostAsync(body, Sign(body, now.AddMinutes(6)));
        using var otherBody = await PostAsync(body, Sign(Notice("item/updated", "another-item"), now));
        using var upperCase = await PostAsync(body, Sign(body, now).ToUpperInvariant().Replace("T=", "t=", StringComparison.Ordinal).Replace("V1=", "v1=", StringComparison.Ordinal));

        foreach (var response in new[] { missing, wrongSecret, old, future, otherBody, upperCase })
        {
            await response.ShouldFailAsync(HttpStatusCode.Unauthorized, "webhook.invalid_signature");
        }

        using var recent = await PostAsync(body, Sign(body, now.AddMinutes(-4)));
        recent.StatusCode.Should().Be(HttpStatusCode.Accepted, "a retry signed four minutes ago is still inside the tolerance");
    }

    [Fact]
    public async Task Without_a_secret_the_webhook_does_not_exist()
    {
        using var off = Factory.WithWebHostBuilder(builder => builder.UseSetting("Pluggy:WebhookSecret", "")).CreateClient();
        var body = Notice("item/updated", ItemId);

        using var response = await off.SendAsync(Request(body, Sign(body, DateTimeOffset.UtcNow)), CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Other_events_and_other_applications_are_accepted_and_ignored()
    {
        await AddConnectionAsync(ItemId);
        AnswerWithSamples(ItemId);

        using var connector = await PostAsync("""{"event":"connector/status_updated","eventId":"e-1","clientId":"test-client","connectorId":200,"data":{"status":"ONLINE"}}""");
        using var created = await PostAsync(Notice("item/created", ItemId));
        using var otherClient = await PostAsync(Notice("item/updated", ItemId, clientId: "other-client"));
        using var noItem = await PostAsync("""{"event":"item/updated","eventId":"e-2","clientId":"test-client"}""");

        new[] { connector, created, otherClient, noItem }.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.Accepted);
        await Task.Delay(Quiet, CancellationToken);
        (await WithDbAsync(db => db.SyncRuns.CountAsync(CancellationToken))).Should().Be(0);
        Pluggy.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task A_body_larger_than_the_limit_is_refused()
    {
        var body = Notice("item/updated", ItemId, extra: new string('x', 70 * 1024));

        using var response = await PostAsync(body);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Neither_the_body_nor_the_item_reach_the_logs()
    {
        Factory.Logs.Clear();
        var privateItem = $"{Marker}-ITEM";
        await AddConnectionAsync(privateItem);
        Pluggy.OnAuth().On($"GET /items/{privateItem}", "{}", HttpStatusCode.BadRequest);

        var body = Notice("item/updated", privateItem, extra: Marker);
        using var refused = await PostAsync(body, signature: null);
        using var unknown = await PostAsync(Notice("item/updated", $"{Marker}-UNKNOWN"));
        using var accepted = await PostAsync(body);
        await WaitForRunsAsync(1);
        await WaitUntilAsync(() => Task.FromResult(
            Factory.Logs.AllText.Contains("A Pluggy webhook named an item that no connection has", StringComparison.Ordinal)));

        Factory.Logs.AllText.Should().Contain(Url, "the requests must have been logged")
            .And.Contain("was queued")
            .And.NotContain(Marker)
            .And.NotContain(ApiFactory.WebhookSecret);
    }

    private static string Notice(string @event, string itemId, string clientId = "test-client", string? extra = null) =>
        $$"""{"event":"{{@event}}","eventId":"{{Guid.NewGuid()}}","clientId":"{{clientId}}","itemId":"{{itemId}}","triggeredBy":"SYNC","clientUserId":"{{extra}}"}""";

    /// <summary>
    /// Signs as the Pluggy guide says, written apart from the app: HMAC-SHA256 with the whole secret as the key,
    /// over "t." and the raw body, in lowercase hex.
    /// </summary>
    private static string Sign(string body, DateTimeOffset at, string secret = ApiFactory.WebhookSecret)
    {
        var t = at.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{t}.{body}"));
        return $"t={t},v1={Convert.ToHexStringLower(digest)}";
    }

    private static HttpRequestMessage Request(string body, string? signature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Url)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body)) { Headers = { ContentType = new MediaTypeHeaderValue("application/json") } },
        };

        if (signature is not null)
        {
            request.Headers.Add("X-Pluggy-Signature", signature);
        }

        return request;
    }

    private Task<HttpResponseMessage> PostAsync(string body) => PostAsync(body, Sign(body, DateTimeOffset.UtcNow));

    private async Task<HttpResponseMessage> PostAsync(string body, string? signature)
    {
        using var request = Request(body, signature);
        return await _pluggy.SendAsync(request, CancellationToken);
    }

    private Task AddConnectionAsync(string itemId) =>
        SaveAsync(BankConnection.Create(UserId, "Inter", itemId, new DateOnly(2027, 12, 22), new DateOnly(2026, 1, 1)).Value);

    private void AnswerWithSamples(string itemId) =>
        Pluggy.OnAuth()
            .On($"GET /items/{itemId}", FakePluggy.Sample("item.json"))
            .On($"GET /accounts?itemId={itemId}&pageSize=500&page=1", FakePluggy.Sample("accounts.json"));

    /// <summary>The consumer runs in the background, so the test waits until the runs it expects are saved.</summary>
    private async Task<List<SyncRun>> WaitForRunsAsync(int count)
    {
        List<SyncRun> runs = [];
        await WaitUntilAsync(async () =>
        {
            runs = await WithDbAsync(db => db.SyncRuns.Where(run => run.FinishedAt != null).ToListAsync(CancellationToken));
            return runs.Count >= count;
        });
        return runs;
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var until = DateTimeOffset.UtcNow + Patience;
        while (!await condition())
        {
            if (DateTimeOffset.UtcNow > until)
            {
                throw new TimeoutException("The webhook consumer did not finish in time.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), CancellationToken);
        }
    }
}
