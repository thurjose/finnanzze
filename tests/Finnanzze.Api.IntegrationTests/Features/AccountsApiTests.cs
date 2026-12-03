using System.Net;
using System.Net.Http.Json;
using System.Text;
using AwesomeAssertions;
using Finnanzze.Api.Features.Accounts;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Features;

public sealed class AccountsApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/accounts";

    [Fact]
    public async Task Account_CanBeCreatedReadUpdatedAndDeleted()
    {
        var created = await CreateAsync();
        created.Should().BeEquivalentTo(new { Name = "Wallet", Type = AccountType.Cash, CurrencyCode = "BRL", Balance = 50m });

        using var update = await Client.PutAsJsonAsync($"{Url}/{created.Id}", new { name = "Pocket", openingBalance = 70m }, CancellationToken);
        (await update.ReadAsync<AccountResponse>(HttpStatusCode.OK)).Name.Should().Be("Pocket");

        var list = await Client.GetFromJsonAsync<AccountResponse[]>(Url, ApiAssertions.Json, CancellationToken);
        list.Should().ContainSingle().Which.OpeningBalance.Should().Be(70m);

        using var delete = await Client.DeleteAsync($"{Url}/{created.Id}", CancellationToken);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var get = await Client.GetAsync($"{Url}/{created.Id}", CancellationToken);
        await get.ShouldFailAsync(HttpStatusCode.NotFound, "account.not_found");
    }

    [Fact]
    public async Task Balance_AddsTheTransactionsToTheOpeningBalance()
    {
        var account = await CreateAsync();
        await SaveAsync(NewTransaction(account.Id, 100m), NewTransaction(account.Id, -30.25m));

        var found = await Client.GetFromJsonAsync<AccountResponse>($"{Url}/{account.Id}", ApiAssertions.Json, CancellationToken);

        found!.Balance.Should().Be(119.75m);
    }

    [Fact]
    public async Task Delete_WithTransactions_IsRefused()
    {
        var account = await CreateAsync();
        await SaveAsync(NewTransaction(account.Id, 100m));

        using var response = await Client.DeleteAsync($"{Url}/{account.Id}", CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.Conflict, "account.has_transactions");
    }

    [Fact]
    public async Task Account_OfAnotherUser_IsInvisible()
    {
        var account = await CreateAsync();
        await CreateOtherUserAsync("other@finnanzze.example");
        using var other = Factory.CreateBrowser();
        await SignInAsync(other, "other@finnanzze.example");

        using var get = await other.GetAsync($"{Url}/{account.Id}", CancellationToken);
        using var update = await other.PutAsJsonAsync($"{Url}/{account.Id}", new { name = "Mine", openingBalance = 0m }, CancellationToken);
        using var delete = await other.DeleteAsync($"{Url}/{account.Id}", CancellationToken);

        await get.ShouldFailAsync(HttpStatusCode.NotFound, "account.not_found");
        await update.ShouldFailAsync(HttpStatusCode.NotFound, "account.not_found");
        await delete.ShouldFailAsync(HttpStatusCode.NotFound, "account.not_found");
        (await other.GetFromJsonAsync<AccountResponse[]>(Url, ApiAssertions.Json, CancellationToken)).Should().BeEmpty();
    }

    [Theory]
    [InlineData(" ", "BRL", "name", "account.invalid_name")]
    [InlineData("Wallet", "REAL", "currencyCode", "account.invalid_currency")]
    public async Task Create_WithInvalidField_SaysWhichOne(string name, string currencyCode, string field, string code)
    {
        using var response = await Client.PostAsJsonAsync(
            Url, new { name, type = "cash", currencyCode, openingBalance = 0m }, CancellationToken);

        await response.ShouldRejectFieldAsync(field, code);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{"name":"Wallet"}""")]
    [InlineData("""{"name":null,"type":"cash","currencyCode":"BRL","openingBalance":0}""")]
    [InlineData("""{"name":"Wallet","type":"unknown","currencyCode":"BRL","openingBalance":0}""")]
    [InlineData("""{"name":"Wallet","type":"cash","currencyCode":"BRL","openingBalance":0,"userId":"x"}""")]
    public async Task Create_WithMalformedBody_IsRefusedWithoutDetails(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await Client.PostAsync(Url, content, CancellationToken);

        await response.ShouldFailAsync(HttpStatusCode.BadRequest, "request.malformed");
        (await response.Content.ReadAsStringAsync(CancellationToken))
            .Should().NotContain("Wallet");
    }

    private async Task<AccountResponse> CreateAsync()
    {
        using var response = await Client.PostAsJsonAsync(
            Url, new { name = "Wallet", type = "cash", currencyCode = "brl", openingBalance = 50m }, CancellationToken);
        return await response.ReadAsync<AccountResponse>(HttpStatusCode.Created);
    }

    private static Transaction NewTransaction(Guid accountId, decimal amount) =>
        Transaction.Create(UserId, accountId, amount, new(2026, 12, 2), "Test").Value;
}
