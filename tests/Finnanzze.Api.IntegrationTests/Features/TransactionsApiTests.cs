using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Transactions;
using Finnanzze.Api.Features.Transfers;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Features;

public sealed class TransactionsApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/transactions";

    private readonly Account _bankA = Account.Create(factory.User.Id, "Bank A", AccountType.Checking, "BRL", 0m).Value;
    private readonly Account _bankB = Account.Create(factory.User.Id, "Bank B", AccountType.Checking, "BRL", 0m).Value;

    [Fact]
    public async Task Transaction_CanBeCreatedReadUpdatedAndDeleted()
    {
        await SaveAsync(_bankA);
        using var create = await Client.PostAsJsonAsync(Url, NewRequest(_bankA.Id, -48.90m), CancellationToken);
        var created = await create.ReadAsync<TransactionResponse>(HttpStatusCode.Created);
        created.Amount.Should().Be(-48.90m);

        using var update = await Client.PutAsJsonAsync(
            $"{Url}/{created.Id}", new { categoryId = (Guid?)null, amount = -50m, date = "2026-12-01", description = "Dinner" }, CancellationToken);
        (await update.ReadAsync<TransactionResponse>(HttpStatusCode.OK)).Description.Should().Be("Dinner");

        using var delete = await Client.DeleteAsync($"{Url}/{created.Id}", CancellationToken);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var get = await Client.GetAsync($"{Url}/{created.Id}", CancellationToken);
        await get.ShouldFailAsync(HttpStatusCode.NotFound, "transaction.not_found");
    }

    [Fact]
    public async Task Create_InTheAccountOfAnotherUser_IsRefused()
    {
        var foreign = Account.Create(Guid.CreateVersion7(), "Foreign", AccountType.Checking, "BRL", 0m).Value;
        await SaveAsync(foreign);

        using var response = await Client.PostAsJsonAsync(Url, NewRequest(foreign.Id, 10m), CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.BadRequest, "transaction.unknown_account");
    }

    [Fact]
    public async Task Create_WithZeroAmount_SaysWhichFieldIsWrong()
    {
        using var response = await Client.PostAsJsonAsync(Url, NewRequest(_bankA.Id, 0m), CancellationToken);

        await response.ShouldRejectFieldAsync("amount", "transaction.invalid_amount");
    }

    [Fact]
    public async Task List_FiltersByPeriodAndAccount_AndPagesWithoutRepeating()
    {
        var november = NewTransaction(_bankA, 1m, new(2026, 11, 30));
        var december = Enumerable.Range(1, 5).Select(day => NewTransaction(_bankA, day, new(2026, 12, 1))).ToArray();
        await SaveAsync([_bankA, _bankB, november, NewTransaction(_bankB, 9m, new(2026, 12, 1)), .. december]);
        var filter = $"{Url}?from=2026-12-01&to=2026-12-31&accountId={_bankA.Id}&pageSize=3";

        var first = await Client.GetFromJsonAsync<TransactionPage>($"{filter}&page=1", ApiAssertions.Json, CancellationToken);
        var second = await Client.GetFromJsonAsync<TransactionPage>($"{filter}&page=2", ApiAssertions.Json, CancellationToken);

        first!.TotalItems.Should().Be(5);
        first.Items.Concat(second!.Items).Select(item => item.Id)
            .Should().BeEquivalentTo(december.Select(item => item.Id));
    }

    [Theory]
    [InlineData("pageSize=101", "pageSize", "page_size.invalid")]
    [InlineData("page=0", "page", "page.invalid")]
    [InlineData("from=2026-12-02&to=2026-12-01", "to", "period.invalid")]
    public async Task List_WithInvalidFilter_SaysWhichOne(string query, string field, string code)
    {
        using var response = await Client.GetAsync(new Uri($"{Url}?{query}", UriKind.Relative), CancellationToken);

        await response.ShouldRejectFieldAsync(field, code);
    }

    [Fact]
    public async Task Transfer_ProtectsTheAmount_AndIsUndoneWhenOneSideIsDeleted()
    {
        var outgoing = NewTransaction(_bankA, -300m, new(2026, 12, 1));
        var incoming = NewTransaction(_bankB, 300m, new(2026, 12, 1));
        await SaveAsync(_bankA, _bankB, outgoing, incoming);
        var request = new { outgoingTransactionId = outgoing.Id, incomingTransactionId = incoming.Id };

        using var create = await Client.PostAsJsonAsync("/api/transfers", request, CancellationToken);
        var transfer = await create.ReadAsync<TransferResponse>(HttpStatusCode.Created);
        (await GetAsync(incoming.Id)).TransferId.Should().Be(transfer.Id);

        using var repeat = await Client.PostAsJsonAsync("/api/transfers", request, CancellationToken);
        await repeat.ShouldFailAsync(HttpStatusCode.Conflict, "transfer.already_linked");

        using var update = await Client.PutAsJsonAsync(
            $"{Url}/{outgoing.Id}", new { categoryId = (Guid?)null, amount = -10m, date = "2026-12-01", description = "Pix" }, CancellationToken);
        await update.ShouldFailAsync(HttpStatusCode.Conflict, "transaction.in_transfer");

        using var delete = await Client.DeleteAsync($"{Url}/{outgoing.Id}", CancellationToken);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetAsync(incoming.Id)).TransferId.Should().BeNull();
    }

    [Fact]
    public async Task Transfer_CanBeUndone_KeepingBothTransactions()
    {
        var outgoing = NewTransaction(_bankA, -300m, new(2026, 12, 1));
        var incoming = NewTransaction(_bankB, 300m, new(2026, 12, 1));
        var transfer = Transfer.Create(outgoing, incoming).Value;
        await SaveAsync(_bankA, _bankB, outgoing, incoming, transfer);

        using var response = await Client.DeleteAsync($"/api/transfers/{transfer.Id}", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetAsync(outgoing.Id)).TransferId.Should().BeNull();
        (await GetAsync(incoming.Id)).TransferId.Should().BeNull();
    }

    private async Task<TransactionResponse> GetAsync(Guid id) =>
        (await Client.GetFromJsonAsync<TransactionResponse>($"{Url}/{id}", ApiAssertions.Json, CancellationToken))!;

    private static object NewRequest(Guid accountId, decimal amount) =>
        new { accountId, categoryId = (Guid?)null, amount, date = "2026-12-02", description = "Lunch" };

    private Transaction NewTransaction(Account account, decimal amount, DateOnly date) =>
        Transaction.Create(UserId, account.Id, amount, date, "Test").Value;
}
