using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Features.Accounts;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Api.Features.Installments;
using Finnanzze.Api.Features.Transactions;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Features;

public sealed class CreditCardsApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static readonly DateOnly Today = TimeProvider.System.Today();

    private readonly Account _card = Account.Create(UserId, "Card", AccountType.CreditCard, "BRL", 0m).Value;
    private readonly Account _bank = Account.Create(UserId, "Bank", AccountType.Checking, "BRL", 1000m).Value;

    [Fact]
    public async Task SavingTheSettings_PutsOlderPurchasesInTheirBills()
    {
        await SaveAsync(_card, _bank, Transaction.Create(UserId, _card.Id, -80m, Today.AddMonths(-2), "Old").Value);

        await ConfigureAsync();

        var bills = await ListBillsAsync();
        bills[0].Total.Should().Be(80m);
        bills[0].Status.Should().Be(BillStatus.Closed);
        bills[0].ClosingDate.Should().BeAfter(Today.AddMonths(-2));
    }

    [Fact]
    public async Task Installments_FillOneBillEach_CountInTheLimit_AndNotInTheBalance()
    {
        await StartAsync();

        await BuyAsync(total: 1000m, count: 4, date: Today.AddMonths(-1));

        var bills = await ListBillsAsync();
        bills.Where(bill => bill.Total > 0).Select(bill => bill.Total).Should().Equal(250m, 250m, 250m, 250m);
        bills.Select(bill => bill.Status).Should().ContainInOrder(BillStatus.Closed, BillStatus.Open, BillStatus.Future);
        (await Client.GetFromJsonAsync<CreditCardResponse[]>("/api/credit-cards", ApiAssertions.Json, CancellationToken))!
            .Single().UsedLimit.Should().Be(1000m);
        (await Client.GetFromJsonAsync<AccountResponse>($"/api/accounts/{_card.Id}", ApiAssertions.Json, CancellationToken))!
            .Balance.Should().Be(-500m, "only the installments up to today count");
        (await ListPurchasesAsync()).Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Total = 1000m, Count = 4, ChargedCount = 1, Remaining = 750m });
    }

    [Theory]
    [InlineData("future", 250)]
    [InlineData("all", 0)]
    public async Task DeletingAPurchase_RemovesOnlyWhatWasAsked(string scope, int expectedTotal)
    {
        await StartAsync();
        await BuyAsync(total: 1000m, count: 4, date: Today.AddMonths(-1));
        var purchase = (await ListPurchasesAsync()).Single();

        using var response = await Client.DeleteAsync($"/api/installment-purchases/{purchase.Id}?scope={scope}", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ListBillsAsync()).Sum(bill => bill.Total).Should().Be(expectedTotal);
        (await ListPurchasesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task OneInstallment_CannotBeDeletedOrHaveItsAmountChangedAlone()
    {
        await StartAsync();
        await BuyAsync(total: 100m, count: 2, date: Today);
        var page = await Client.GetFromJsonAsync<TransactionPage>($"/api/transactions?accountId={_card.Id}", ApiAssertions.Json, CancellationToken);
        var installment = page!.Items[0];
        installment.Should().BeEquivalentTo(new { InstallmentNumber = 2, InstallmentCount = 2 });

        using var delete = await Client.DeleteAsync($"/api/transactions/{installment.Id}", CancellationToken);
        using var update = await Client.PutAsJsonAsync(
            $"/api/transactions/{installment.Id}",
            new { categoryId = (Guid?)null, amount = -1m, date = installment.Date, description = "Shoes" },
            CancellationToken);

        await delete.ShouldFailAsync(HttpStatusCode.Conflict, "transaction.in_installments");
        await update.ShouldFailAsync(HttpStatusCode.Conflict, "transaction.in_installments");
    }

    [Fact]
    public async Task Payment_CanBePartial_MovesTheMoney_AndDoesNotChangeTheBillTotal()
    {
        await StartAsync();
        await BuyAsync(total: 200m, count: 2, date: Today.AddMonths(-1));
        var bill = (await ListBillsAsync()).First(item => item.Total > 0);

        await PayAsync(bill.Id, 40m);
        (await ListBillsAsync()).Single(item => item.Id == bill.Id)
            .Should().BeEquivalentTo(new { Total = 100m, Paid = 40m, Status = BillStatus.Closed });
        await PayAsync(bill.Id, 60m);
        (await ListBillsAsync()).Single(item => item.Id == bill.Id)
            .Should().BeEquivalentTo(new { Total = 100m, Paid = 100m, Status = BillStatus.Paid });

        (await Client.GetFromJsonAsync<AccountResponse>($"/api/accounts/{_bank.Id}", ApiAssertions.Json, CancellationToken))!
            .Balance.Should().Be(900m);
    }

    [Fact]
    public async Task Refund_LowersTheBill()
    {
        await StartAsync();
        await CreateTransactionAsync(-100m);
        await CreateTransactionAsync(30m);

        (await ListBillsAsync()).Single(bill => bill.Status == BillStatus.Open).Total.Should().Be(70m);
    }

    [Fact]
    public async Task ChangingTheDate_MovesThePurchaseToAnotherBill()
    {
        await StartAsync();
        await CreateTransactionAsync(-100m);
        var page = await Client.GetFromJsonAsync<TransactionPage>($"/api/transactions?accountId={_card.Id}", ApiAssertions.Json, CancellationToken);

        using var response = await Client.PutAsJsonAsync(
            $"/api/transactions/{page!.Items[0].Id}",
            new { categoryId = (Guid?)null, amount = -100m, date = Today.AddMonths(-3), description = "Moved" },
            CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ListBillsAsync()).Single(bill => bill.Total > 0).ClosingDate.Should().BeBefore(Today);
    }

    [Fact]
    public async Task Card_OfAnotherUser_IsInvisible()
    {
        await StartAsync();
        await BuyAsync(total: 100m, count: 2, date: Today);
        var bill = (await ListBillsAsync())[0];
        await CreateOtherUserAsync("other@finnanzze.example");
        using var other = Factory.CreateBrowser();
        await SignInAsync(other, "other@finnanzze.example");

        using var bills = await other.GetAsync($"/api/credit-cards/{_card.Id}/bills", CancellationToken);
        using var save = await other.PutAsJsonAsync($"/api/credit-cards/{_card.Id}", new { limit = 1m, closingDay = 1, dueDay = 2 }, CancellationToken);
        using var pay = await other.PostAsJsonAsync($"/api/bills/{bill.Id}/payments", new { fromAccountId = _bank.Id, amount = 1m, date = Today, description = "x" }, CancellationToken);

        await bills.ShouldFailAsync(HttpStatusCode.NotFound, "credit_card.not_found");
        await save.ShouldFailAsync(HttpStatusCode.NotFound, "account.not_found");
        await pay.ShouldFailAsync(HttpStatusCode.NotFound, "bill.not_found");
        (await other.GetStringAsync("/api/installment-purchases", CancellationToken)).Should().Be("[]");
    }

    private async Task StartAsync()
    {
        await SaveAsync(_card, _bank);
        await ConfigureAsync();
    }

    private async Task ConfigureAsync()
    {
        using var response = await Client.PutAsJsonAsync(
            $"/api/credit-cards/{_card.Id}", new { limit = 5000m, closingDay = 15, dueDay = 22 }, CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private async Task BuyAsync(decimal total, int count, DateOnly date)
    {
        using var response = await Client.PostAsJsonAsync(
            "/api/installment-purchases",
            new { accountId = _card.Id, categoryId = (Guid?)null, total, count, date, description = "Notebook" },
            CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(CancellationToken));
    }

    private async Task CreateTransactionAsync(decimal amount)
    {
        using var response = await Client.PostAsJsonAsync(
            "/api/transactions",
            new { accountId = _card.Id, categoryId = (Guid?)null, amount, date = Today, description = "Test" },
            CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private async Task PayAsync(Guid billId, decimal amount)
    {
        using var response = await Client.PostAsJsonAsync(
            $"/api/bills/{billId}/payments",
            new { fromAccountId = _bank.Id, amount, date = Today, description = "Bill payment" },
            CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private async Task<BillResponse[]> ListBillsAsync() =>
        (await Client.GetFromJsonAsync<BillResponse[]>($"/api/credit-cards/{_card.Id}/bills", ApiAssertions.Json, CancellationToken))!;

    private async Task<InstallmentPurchaseResponse[]> ListPurchasesAsync() =>
        (await Client.GetFromJsonAsync<InstallmentPurchaseResponse[]>("/api/installment-purchases", ApiAssertions.Json, CancellationToken))!;
}
