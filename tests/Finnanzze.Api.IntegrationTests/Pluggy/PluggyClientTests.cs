using System.Net;
using AwesomeAssertions;
using Finnanzze.Api.Features.Pluggy;
using Microsoft.Extensions.Options;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Pluggy;

public sealed class PluggyClientTests : IDisposable
{
    private const string ItemId = "0b8f9f5e-1111-4c1a-9d0e-000000000001";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private readonly FakePluggy _pluggy = new();
    private readonly PluggyApiKeyStore _keys = new(TimeProvider.System);

    private PluggyClient CreateClient(string? clientId = "client-id") => new(
        new HttpClient(_pluggy) { BaseAddress = new Uri("https://api.pluggy.ai") },
        _keys,
        Options.Create(new PluggyOptions { ClientId = clientId, ClientSecret = "client-secret" }));

    public void Dispose()
    {
        _pluggy.Dispose();
        _keys.Dispose();
    }

    [Fact]
    public async Task Authenticates_once_and_sends_the_key_on_every_call()
    {
        _pluggy.OnAuth().On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"));
        var client = CreateClient();

        await client.GetItemAsync(ItemId, CancellationToken);
        await client.GetItemAsync(ItemId, CancellationToken);

        _pluggy.Requests.Select(r => r.Route).Should().Equal("POST /auth", $"GET /items/{ItemId}", $"GET /items/{ItemId}");
        _pluggy.Requests[0].Body.Should().Be("""{"clientId":"client-id","clientSecret":"client-secret"}""");
        _pluggy.Requests.Skip(1).Should().OnlyContain(r => r.ApiKey == "key-1");
    }

    [Fact]
    public async Task Reads_the_item()
    {
        _pluggy.OnAuth().On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"));

        var item = await CreateClient().GetItemAsync(ItemId, CancellationToken);

        item.Status.Should().Be("UPDATED");
        item.Connector!.Name.Should().Be("MeuPluggy");
        item.LastUpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 21, 22, 4, 55, 3, TimeSpan.Zero));
    }

    [Fact]
    public async Task Reads_the_accounts_with_their_card_data()
    {
        _pluggy.OnAuth().On($"GET /accounts?itemId={ItemId}&pageSize=500&page=1", FakePluggy.Sample("accounts.json"));

        var accounts = await CreateClient().GetAccountsAsync(ItemId, CancellationToken);

        accounts.Select(a => (a.Type, a.Subtype)).Should().Equal(("BANK", "CHECKING_ACCOUNT"), ("CREDIT", "CREDIT_CARD"));
        accounts[0].Balance.Should().Be(1520.37m);
        accounts[1].CreditData!.BalanceDueDate.Should().Be(new DateTimeOffset(2027, 1, 18, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Follows_the_cursor_until_the_last_page()
    {
        _pluggy.OnAuth()
            .On("GET /v2/transactions?accountId=acc-checking&dateFrom=2025-12-01", FakePluggy.Sample("transactions-page1.json"))
            .On("GET /v2/transactions?accountId=acc-checking&after=cursor-2", FakePluggy.Sample("transactions-page2.json"));

        var transactions = await CreateClient().GetTransactionsAsync("acc-checking", new DateOnly(2025, 12, 1), CancellationToken);

        transactions.Select(t => t.Id).Should().Equal("tx-1", "tx-2");
        transactions[0].Amount.Should().Be(-200.15m);
        transactions[0].Date.Should().Be(new DateTimeOffset(2026, 12, 10, 1, 19, 18, TimeSpan.Zero));
        transactions[0].PaymentData!.Receiver!.DocumentNumber!.Value.Should().Be("00000000000");
        transactions[1].PaymentData!.Receiver!.DocumentNumber!.Type.Should().Be("CNPJ");
    }

    [Fact]
    public async Task A_refused_call_throws_with_only_the_status_and_the_code()
    {
        _pluggy.OnAuth().On(
            $"GET /items/{ItemId}",
            """{"code":404,"codeDescription":"ITEM_NOT_FOUND","message":"Item not found"}""",
            HttpStatusCode.NotFound);

        var act = () => CreateClient().GetItemAsync(ItemId, CancellationToken);

        var error = (await act.Should().ThrowAsync<PluggyException>()).Which;
        error.Status.Should().Be(404);
        error.Code.Should().Be("ITEM_NOT_FOUND");
        error.Message.Should().NotContain(ItemId, "ids stay out of errors and logs (D-090)");
    }

    [Fact]
    public async Task A_rejected_key_is_forgotten_so_the_next_call_asks_for_a_new_one()
    {
        _pluggy.OnAuth("old").OnAuth("new")
            .On($"GET /items/{ItemId}", """{"code":401,"codeDescription":"INVALID_API_KEY"}""", HttpStatusCode.Unauthorized)
            .On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"));
        var client = CreateClient();

        await FluentActions.Awaiting(() => client.GetItemAsync(ItemId, CancellationToken)).Should().ThrowAsync<PluggyException>();
        await client.GetItemAsync(ItemId, CancellationToken);

        _pluggy.Requests.Where(r => r.Route.StartsWith("GET", StringComparison.Ordinal)).Select(r => r.ApiKey).Should().Equal("old", "new");
    }

    [Fact]
    public async Task Without_credentials_it_does_not_call_Pluggy()
    {
        var act = () => CreateClient(clientId: null).GetItemAsync(ItemId, CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _pluggy.Requests.Should().BeEmpty();
    }
}
