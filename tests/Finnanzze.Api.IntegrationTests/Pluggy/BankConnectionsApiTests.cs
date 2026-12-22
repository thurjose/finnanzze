using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Finnanzze.Api.Data;
using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Pluggy;

public sealed class BankConnectionsApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/bank-connections";
    private const string ItemId = "0b8f9f5e-1111-4c1a-9d0e-000000000001";

    private FakePluggy Pluggy => Factory.Pluggy;

    /// <summary>Pluggy answers with the sample item, its two accounts and two pages of checking transactions.</summary>
    private void AnswerWithSamples()
    {
        Pluggy.OnAuth()
            .On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"))
            .On($"GET /accounts?itemId={ItemId}&pageSize=500&page=1", FakePluggy.Sample("accounts.json"))
            .On("GET /v2/transactions?accountId=acc-checking&dateFrom=*", FakePluggy.Sample("transactions-page1.json"))
            .On("GET /v2/transactions?accountId=acc-checking&after=cursor-2", FakePluggy.Sample("transactions-page2.json"))
            .On("GET /v2/transactions?accountId=acc-card&dateFrom=*", """{"results":[],"next":null}""");
    }

    private async Task<BankConnectionResponse> CreateConnectionAsync(int? historyMonths = 12)
    {
        using var response = await Client.PostAsJsonAsync(
            Url, new { name = "Inter", itemId = ItemId, consentExpiresOn = "2027-12-22", historyMonths }, CancellationToken);
        return await response.ReadAsync<BankConnectionResponse>(HttpStatusCode.Created);
    }

    private async Task<BankConnectionResponse> ChooseAsync(BankConnectionResponse connection, string externalId, object choice)
    {
        var account = connection.Accounts.Single(account => account.Name == externalId);
        using var response = await Client.PutAsJsonAsync($"{Url}/{connection.Id}/accounts/{account.Id}", choice, CancellationToken);
        return await response.ReadAsync<BankConnectionResponse>(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Adding_a_connection_syncs_it_and_lists_its_accounts_to_choose()
    {
        AnswerWithSamples();

        var connection = await CreateConnectionAsync();

        connection.Should().BeEquivalentTo(new { Name = "Inter", ItemId, Status = "UPDATED", LastError = (string?)null });
        connection.LastSyncedAt.Should().NotBeNull();
        connection.HistoryFrom.Should().BeBefore(DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(-11));
        connection.Accounts.Select(account => (account.Name, account.SuggestedType, account.Choice)).Should().BeEquivalentTo(
            [("Conta Corrente", AccountType.Checking, ExternalAccountChoice.Pending), ("Cartao Ficticio", AccountType.CreditCard, ExternalAccountChoice.Pending)]);
        connection.Accounts.Single(account => account.Name == "Conta Corrente").NumberEnd.Should().Be("56-7");
        Pluggy.Requests.Should().NotContain(request => request.Route.StartsWith("GET /v2/transactions", StringComparison.Ordinal),
            "nothing is imported before the user chooses");
    }

    [Fact]
    public async Task The_ids_of_the_bank_never_reach_the_logs()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });

        Factory.Logs.AllText.Should().Contain("/api/bank-connections", "the requests must have been logged")
            .And.NotContain(ItemId)
            .And.NotContain("acc-checking")
            .And.NotContain("11111111000111");
    }

    [Fact]
    public async Task The_same_item_cannot_be_added_twice()
    {
        AnswerWithSamples();
        await CreateConnectionAsync();

        using var response = await Client.PostAsJsonAsync(
            Url, new { name = "Again", itemId = ItemId, consentExpiresOn = "2027-12-22", historyMonths = 12 }, CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.Conflict, "sync.duplicate_item");
    }

    [Fact]
    public async Task Only_the_offered_history_choices_are_accepted()
    {
        using var response = await Client.PostAsJsonAsync(
            Url, new { name = "Inter", itemId = ItemId, consentExpiresOn = "2027-12-22", historyMonths = 2 }, CancellationToken);

        await response.ShouldRejectFieldAsync("historyMonths", "sync.invalid_history");
    }

    [Fact]
    public async Task Creating_an_account_imports_its_history_and_matches_the_bank_balance()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();

        var chosen = await ChooseAsync(connection, "Conta Corrente", new { action = "create" });

        var external = chosen.Accounts.Single(account => account.Name == "Conta Corrente");
        external.Choice.Should().Be(ExternalAccountChoice.Linked);
        var account = await WithDbAsync(db => db.Accounts.SingleAsync(item => item.Id == external.AccountId, CancellationToken));
        account.Should().BeEquivalentTo(new { Name = "Conta Corrente", Type = AccountType.Checking, CurrencyCode = "BRL" });

        var transactions = await WithDbAsync(db => db.Transactions.Where(item => item.AccountId == account.Id)
            .OrderBy(item => item.Date).ToListAsync(CancellationToken));
        transactions.Select(item => (item.ExternalId, item.Amount, item.Date)).Should().Equal(
            ("tx-1", -200.15m, new DateOnly(2026, 12, 9)), // 01:19 UTC is still the day before in São Paulo
            ("tx-2", -87.9m, new DateOnly(2026, 12, 15)));
        transactions[0].SamePerson.Should().BeTrue();
        transactions[1].CounterpartDocument.Should().Be("11111111000111");

        // 1520.37 at the bank minus the 288.05 imported
        account.OpeningBalance.Should().Be(1808.42m);
    }

    [Fact]
    public async Task Linking_an_existing_account_keeps_its_opening_balance_and_a_new_sync_does_not_duplicate()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        var existing = Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 10m).Value;
        await SaveAsync(existing);

        await ChooseAsync(connection, "Conta Corrente", new { action = "link", accountId = existing.Id });
        using var sync = await Client.PostAsync($"{Url}/{connection.Id}/sync", null, CancellationToken);
        sync.StatusCode.Should().Be(HttpStatusCode.OK);

        var count = await WithDbAsync(db => db.Transactions.CountAsync(item => item.AccountId == existing.Id, CancellationToken));
        count.Should().Be(2);
        var account = await WithDbAsync(db => db.Accounts.SingleAsync(item => item.Id == existing.Id, CancellationToken));
        account.OpeningBalance.Should().Be(10m);
    }

    [Fact]
    public async Task An_account_already_linked_cannot_receive_a_second_Pluggy_account()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        var existing = Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 0m).Value;
        await SaveAsync(existing);
        await ChooseAsync(connection, "Conta Corrente", new { action = "link", accountId = existing.Id });

        var card = connection.Accounts.Single(account => account.Name == "Cartao Ficticio");
        using var response = await Client.PutAsJsonAsync(
            $"{Url}/{connection.Id}/accounts/{card.Id}", new { action = "link", accountId = existing.Id }, CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.Conflict, "sync.account_already_linked");
    }

    [Fact]
    public async Task An_ignored_account_is_never_imported()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();

        var chosen = await ChooseAsync(connection, "Conta Corrente", new { action = "ignore" });
        using var sync = await Client.PostAsync($"{Url}/{connection.Id}/sync", null, CancellationToken);

        chosen.Accounts.Single(account => account.Name == "Conta Corrente").Choice.Should().Be(ExternalAccountChoice.Ignored);
        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(0);
    }

    [Fact]
    public async Task A_deleted_transaction_does_not_come_back_in_the_next_sync()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });
        var transaction = await WithDbAsync(db => db.Transactions.SingleAsync(item => item.ExternalId == "tx-1", CancellationToken));
        using var delete = await Client.DeleteAsync($"/api/transactions/{transaction.Id}", CancellationToken);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var sync = await Client.PostAsync($"{Url}/{connection.Id}/sync", null, CancellationToken);

        (await WithDbAsync(db => db.Transactions.Select(item => item.ExternalId).ToListAsync(CancellationToken)))
            .Should().Equal("tx-2");
    }

    [Fact]
    public async Task A_failure_at_Pluggy_is_kept_on_the_connection()
    {
        Pluggy.OnAuth().On(
            $"GET /items/{ItemId}", """{"code":404,"codeDescription":"ITEM_NOT_FOUND"}""", HttpStatusCode.NotFound);

        var connection = await CreateConnectionAsync();

        connection.LastError.Should().Be("ITEM_NOT_FOUND");
        connection.LastSyncedAt.Should().BeNull();
        connection.Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task The_connection_can_be_renamed_and_removed_keeping_the_transactions()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });

        using var update = await Client.PutAsJsonAsync(
            $"{Url}/{connection.Id}", new { name = "Banco Inter", consentExpiresOn = "2027-11-30" }, CancellationToken);
        (await update.ReadAsync<BankConnectionResponse>(HttpStatusCode.OK)).Should().BeEquivalentTo(
            new { Name = "Banco Inter", ConsentExpiresOn = new DateOnly(2027, 11, 30) });

        using var delete = await Client.DeleteAsync($"{Url}/{connection.Id}", CancellationToken);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var list = await Client.GetFromJsonAsync<BankConnectionsResponse>(Url, ApiAssertions.Json, CancellationToken);
        list!.IsConfigured.Should().BeTrue();
        list.Connections.Should().BeEmpty();
        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(2);
    }

    [Fact]
    public async Task A_renewed_item_with_new_ids_keeps_the_accounts_and_does_not_duplicate()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });

        // The new item has the same accounts and transactions, all with new ids
        const string NewItem = "0b8f9f5e-2222-4c1a-9d0e-000000000002";
        Pluggy.Reset();
        Pluggy.OnAuth()
            .On($"GET /items/{NewItem}", FakePluggy.Sample("item.json"))
            .On($"GET /accounts?itemId={NewItem}&pageSize=500&page=1", FakePluggy.Sample("accounts.json").Replace("\"acc-", "\"new-acc-", StringComparison.Ordinal))
            .On("GET /v2/transactions?accountId=new-acc-checking&dateFrom=*", FakePluggy.Sample("transactions-page1.json")
                .Replace("\"tx-1\"", "\"new-tx-1\"", StringComparison.Ordinal)
                .Replace("accountId=acc-checking&after=cursor-2", "accountId=new-acc-checking&after=cursor-2", StringComparison.Ordinal))
            .On("GET /v2/transactions?accountId=new-acc-checking&after=cursor-2", FakePluggy.Sample("transactions-page2.json")
                .Replace("\"tx-2\"", "\"new-tx-2\"", StringComparison.Ordinal))
            .On("GET /v2/transactions?accountId=new-acc-card&dateFrom=*", """{"results":[],"next":null}""");

        using var renew = await Client.PutAsJsonAsync(
            $"{Url}/{connection.Id}/item", new { itemId = NewItem, consentExpiresOn = "2028-12-22" }, CancellationToken);

        var renewed = await renew.ReadAsync<BankConnectionResponse>(HttpStatusCode.OK);
        renewed.Should().BeEquivalentTo(new { ItemId = NewItem, LastError = (string?)null });
        renewed.Accounts.Should().HaveCount(2);
        renewed.Accounts.Single(account => account.Name == "Conta Corrente").Choice.Should().Be(ExternalAccountChoice.Linked);
        (await WithDbAsync(db => db.Transactions.Select(item => item.ExternalId).OrderBy(id => id).ToListAsync(CancellationToken)))
            .Should().Equal("new-tx-1", "new-tx-2");
    }

    [Fact]
    public async Task A_renewal_cannot_use_the_item_of_another_connection()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await SaveAsync(BankConnection.Create(UserId, "Bradesco", "item-taken", new DateOnly(2027, 12, 22), new DateOnly(2025, 12, 22)).Value);

        using var renew = await Client.PutAsJsonAsync(
            $"{Url}/{connection.Id}/item", new { itemId = "item-taken", consentExpiresOn = "2028-12-22" }, CancellationToken);

        await renew.ShouldFailAsync(HttpStatusCode.Conflict, "sync.duplicate_item");
    }

    [Fact]
    public async Task Every_sync_is_kept_in_the_history_of_the_connection()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });
        Pluggy.Reset();
        Pluggy.OnAuth().On($"GET /items/{ItemId}", """{"code":404,"codeDescription":"ITEM_NOT_FOUND"}""", HttpStatusCode.NotFound);
        using var failed = await Client.PostAsync($"{Url}/{connection.Id}/sync", null, CancellationToken);

        var runs = await Client.GetFromJsonAsync<SyncRunResponse[]>($"{Url}/{connection.Id}/runs", ApiAssertions.Json, CancellationToken);

        runs!.Select(run => (run.Trigger, run.Imported, run.ErrorCode)).Should().Equal(
            (SyncTrigger.Manual, 0, "ITEM_NOT_FOUND"),
            (SyncTrigger.Manual, 2, null),
            (SyncTrigger.Manual, 0, null));
        runs.Should().OnlyContain(run => run.FinishedAt != null);
    }

    [Fact]
    public async Task Two_syncs_of_the_same_connection_at_once_never_import_twice()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });
        await WithDbAsync(async db =>
        {
            await db.Transactions.ExecuteDeleteAsync(CancellationToken);
            return 0;
        });

        var syncs = await Task.WhenAll(
            Client.PostAsync($"{Url}/{connection.Id}/sync", null, CancellationToken),
            Client.PostAsync($"{Url}/{connection.Id}/sync", null, CancellationToken));

        syncs.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
        Array.ForEach(syncs, response => response.Dispose());
        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(2);
    }

    [Fact]
    public async Task Deleting_a_linked_account_sends_its_Pluggy_account_back_to_the_choice()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        var linked = await ChooseAsync(connection, "Cartao Ficticio", new { action = "create" });
        var accountId = linked.Accounts.Single(account => account.Name == "Cartao Ficticio").AccountId;

        using var delete = await Client.DeleteAsync($"/api/accounts/{accountId}", CancellationToken);

        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var after = await Client.GetFromJsonAsync<BankConnectionsResponse>(Url, ApiAssertions.Json, CancellationToken);
        after!.Connections.Single().Accounts.Single(account => account.Name == "Cartao Ficticio")
            .Should().BeEquivalentTo(new { Choice = ExternalAccountChoice.Pending, AccountId = (Guid?)null });
    }

    [Fact]
    public async Task A_linked_account_that_Pluggy_stopped_listing_does_not_fail_the_sync()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });

        // Pluggy now lists only the card, with a number that no old account has
        var onlyCard = JsonSerializer.Serialize(new
        {
            results = new[]
            {
                new { id = "acc-other", type = "CREDIT", subtype = "CREDIT_CARD", name = "Outro", number = "9999", balance = 0m, currencyCode = "BRL" },
            },
            totalPages = 1,
        });
        Pluggy.Reset();
        Pluggy.OnAuth()
            .On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"))
            .On($"GET /accounts?itemId={ItemId}&pageSize=500&page=1", onlyCard);

        using var sync = await Client.PostAsync($"{Url}/{connection.Id}/sync", null, CancellationToken);

        var synced = await sync.ReadAsync<BankConnectionResponse>(HttpStatusCode.OK);
        synced.LastError.Should().BeNull();
        Pluggy.Requests.Should().NotContain(request => request.Route.Contains("acc-checking", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_job_syncs_as_the_owner_of_the_connection()
    {
        AnswerWithSamples();
        var connection = await CreateConnectionAsync();
        await ChooseAsync(connection, "Conta Corrente", new { action = "create" });

        // Outside a request, as the job does: the scope acts for the owner of the connection
        await using (var scope = Factory.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<JobUser>().Id = UserId;
            var db = scope.ServiceProvider.GetRequiredService<FinnanzzeDbContext>();
            var saved = await db.BankConnections.SingleAsync(item => item.Id == connection.Id, CancellationToken);
            await scope.ServiceProvider.GetRequiredService<BankImporter>().SyncAsync(saved, SyncTrigger.Job, CancellationToken);
        }

        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(2);
    }
}
