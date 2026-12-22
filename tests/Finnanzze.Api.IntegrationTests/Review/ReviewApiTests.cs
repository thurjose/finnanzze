using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Data.Configurations;
using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Api.Features.Review;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Api.IntegrationTests.Pluggy;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Rules;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Review;

public sealed class ReviewApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/review";
    private const string ItemId = "0b8f9f5e-1111-4c1a-9d0e-000000000001";

    private static readonly DateOnly Today = TimeProvider.System.Today();

    private static string PluggyTransaction(string id, decimal amount, DateOnly date, string? document = null)
    {
        var party = document is null ? null : new { documentNumber = new { type = "CPF", value = document } };

        return JsonSerializer.Serialize(new
        {
            id,
            description = "PIX",
            amount,
            currencyCode = "BRL",

            // 15:00 UTC is noon in São Paulo, so the day does not move
            date = $"{date:yyyy-MM-dd}T15:00:00.000Z",
            type = amount < 0 ? "DEBIT" : "CREDIT",
            status = "POSTED",
            category = (string?)null,
            categoryId = (string?)null,
            operationType = "PIX",
            paymentData = party is null ? null : new { payer = party, receiver = party },
            creditCardMetadata = (object?)null,
        });
    }

    /// <summary>Adds a connection through the API and links its checking account to an existing account, importing it.</summary>
    private async Task LinkThroughPluggyAsync(Account account, params string[] transactions)
    {
        Factory.Pluggy.OnAuth()
            .On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"))
            .On($"GET /accounts?itemId={ItemId}&pageSize=500&page=1", FakePluggy.Sample("accounts.json"))
            .On("GET /v2/transactions?accountId=acc-checking&dateFrom=*", $$"""{"results":[{{string.Join(',', transactions)}}],"next":null}""");

        using var create = await Client.PostAsJsonAsync(
            "/api/bank-connections", new { name = "Inter", itemId = ItemId, consentExpiresOn = Today.AddYears(1), historyMonths = 12 }, CancellationToken);
        var connection = await create.ReadAsync<BankConnectionResponse>(HttpStatusCode.Created);
        var external = connection.Accounts.Single(item => item.Name == "Conta Corrente");

        using var link = await Client.PutAsJsonAsync(
            $"/api/bank-connections/{connection.Id}/accounts/{external.Id}", new { action = "link", accountId = account.Id }, CancellationToken);
        link.StatusCode.Should().Be(HttpStatusCode.OK, await link.Content.ReadAsStringAsync(CancellationToken));
    }

    /// <summary>An account linked to a Pluggy account, saved directly, for the tests that do not need an import.</summary>
    private async Task<Account> LinkedAccountAsync(Guid? userId = null, int historyMonths = 12)
    {
        var owner = userId ?? UserId;
        var account = NewAccount("Inter", owner);
        var connection = BankConnection.Create(
            owner, "Inter", $"item-{Guid.CreateVersion7()}", Today.AddYears(1), Today.AddMonths(-historyMonths)).Value;
        var external = ExternalAccount.Create(owner, connection.Id, "acc-checking", "Conta Corrente", AccountType.Checking, null, "BRL", 0m);
        external.LinkTo(account).Should().BeNull();
        await SaveAsync(account, connection, external);
        return account;
    }

    private static Account NewAccount(string name, Guid? userId = null, string currency = "BRL") =>
        Account.Create(userId ?? UserId, name, AccountType.Checking, currency, 0m).Value;

    private static Transaction Manual(Account account, decimal amount, int daysAgo) =>
        Transaction.Create(account.UserId, account.Id, amount, Today.AddDays(-daysAgo), "Typed").Value;

    private static Transaction Imported(Account account, decimal amount, int daysAgo, bool samePerson = false) =>
        Transaction.CreateImported(account.UserId, account.Id, new ImportedData(
            $"tx-{Guid.CreateVersion7()}", amount, Today.AddDays(-daysAgo), "PIX", false, null, samePerson, null)).Value;

    private async Task<ReviewResponse> GetReviewAsync()
    {
        using var response = await Client.GetAsync(Url, CancellationToken);
        return await response.ReadAsync<ReviewResponse>(HttpStatusCode.OK);
    }

    private async Task<HttpResponseMessage> PostAsync(string path, object? body = null) =>
        await Client.PostAsJsonAsync($"{Url}{path}", body, CancellationToken);

    private Task<Transaction> FindAsync(string externalId) =>
        WithDbAsync(db => db.Transactions.SingleAsync(item => item.ExternalId == externalId, CancellationToken));

    [Fact]
    public async Task The_import_merges_a_single_candidate_keeping_its_category_and_its_place_in_a_transfer()
    {
        var inter = NewAccount("Inter");
        var nubank = NewAccount("Nubank");
        var food = Category.Create(UserId, "Food", CategoryKind.Expense, "utensils", "#D98A1C").Value;
        var lunch = Manual(inter, -120m, daysAgo: 3);
        lunch.Categorize(food.Id);
        var sent = Manual(inter, -500m, daysAgo: 4);
        var received = Manual(nubank, 500m, daysAgo: 4);
        await SaveAsync(inter, nubank, food, lunch, sent, received, Transfer.Create(sent, received).Value);

        await LinkThroughPluggyAsync(
            inter, PluggyTransaction("tx-lunch", -120m, Today.AddDays(-2)), PluggyTransaction("tx-sent", -500m, Today.AddDays(-4)));

        var importedLunch = await FindAsync("tx-lunch");
        importedLunch.CategoryId.Should().Be(food.Id);
        importedLunch.MergedAt.Should().NotBeNull();
        var importedSent = await FindAsync("tx-sent");
        var transfer = await WithDbAsync(db => db.Transfers.SingleAsync(CancellationToken));
        transfer.OutgoingTransactionId.Should().Be(importedSent.Id);
        transfer.IncomingTransactionId.Should().Be(received.Id);

        // The manual rows are soft deleted: out of every list, but still in the table
        var remaining = await WithDbAsync(db => db.Transactions.Where(item => item.AccountId == inter.Id)
            .Select(item => item.ExternalId).ToListAsync(CancellationToken));
        remaining.Should().BeEquivalentTo(["tx-lunch", "tx-sent"]);
        var deleted = await WithDbAsync(db => db.Transactions
            .IgnoreQueryFilters([EntityConfiguration<Transaction>.SoftDeleteFilter])
            .CountAsync(item => item.DeletedAt != null, CancellationToken));
        deleted.Should().Be(2);

        var run = await WithDbAsync(db => db.SyncRuns.OrderByDescending(item => item.StartedAt).FirstAsync(CancellationToken));
        run.Should().BeEquivalentTo(new { Imported = 2, Merged = 2 });
        (await GetReviewAsync()).Count.Should().Be(0);
    }

    [Fact]
    public async Task The_import_categorizes_by_rule_and_a_merge_keeps_the_manual_category()
    {
        var inter = NewAccount("Inter");
        var categories = DefaultCategories.CreateFor(UserId, "pt-BR");
        var food = categories[0];
        var typed = Manual(inter, -8m, daysAgo: 1);
        typed.Categorize(categories[1].Id);
        await SaveAsync([inter, .. categories, typed]);
        await SaveAsync(CategoryRule.Create(UserId, 0, new CategoryRuleData(food.Id, "PIX", null, null, null, null, null, null)).Value);

        await LinkThroughPluggyAsync(
            inter, PluggyTransaction("tx-rule", -50m, Today.AddDays(-3)), PluggyTransaction("tx-merged", -8m, Today.AddDays(-1)));

        (await FindAsync("tx-rule")).CategoryId.Should().Be(food.Id);
        (await FindAsync("tx-merged")).CategoryId.Should().Be(categories[1].Id, "the category the user chose wins over a rule");
    }

    [Fact]
    public async Task A_later_sync_keeps_a_transfer_side_and_brings_what_has_no_description()
    {
        var inter = NewAccount("Inter");
        var nubank = NewAccount("Nubank");
        await SaveAsync(inter, nubank);
        await LinkThroughPluggyAsync(inter, PluggyTransaction("tx-pending", -50m, Today.AddDays(-1)).Replace("\"POSTED\"", "\"PENDING\"", StringComparison.Ordinal));
        var incoming = Manual(nubank, 50m, daysAgo: 1);
        await SaveAsync(incoming, Transfer.Create(await FindAsync("tx-pending"), incoming).Value);

        var changed = PluggyTransaction("tx-pending", -55m, Today.AddDays(-1)).Replace("\"POSTED\"", "\"PENDING\"", StringComparison.Ordinal);
        var blank = PluggyTransaction("tx-blank", -12.345m, Today).Replace("\"PIX\",", "\"   \",", StringComparison.Ordinal);
        Factory.Pluggy.Reset();
        Factory.Pluggy.OnAuth()
            .On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"))
            .On($"GET /accounts?itemId={ItemId}&pageSize=500&page=1", FakePluggy.Sample("accounts.json"))
            .On("GET /v2/transactions?accountId=acc-checking&dateFrom=*", $$"""{"results":[{{changed}},{{blank}}],"next":null}""");
        var connectionId = await WithDbAsync(db => db.BankConnections.Select(item => item.Id).SingleAsync(CancellationToken));

        using var sync = await Client.PostAsync(new Uri($"/api/bank-connections/{connectionId}/sync", UriKind.Relative), null, CancellationToken);

        sync.StatusCode.Should().Be(HttpStatusCode.OK);
        (await FindAsync("tx-pending")).Amount.Should().Be(-50m, "the other side of the transfer still says 50");
        (await FindAsync("tx-blank")).Should().BeEquivalentTo(new { Amount = -12.35m, Description = "—" });
    }

    [Fact]
    public async Task The_import_does_not_merge_installments()
    {
        var inter = NewAccount("Inter");
        var plan = InstallmentPurchase.Create(UserId, inter.Id, null, 200m, 2, Today.AddDays(-1), "Phone").Value;
        await SaveAsync([inter, plan.Purchase, .. plan.Installments]);

        await LinkThroughPluggyAsync(inter, PluggyTransaction("tx-phone", -100m, Today.AddDays(-1)));

        (await FindAsync("tx-phone")).MergedAt.Should().BeNull();
        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(3);
    }

    [Fact]
    public async Task The_import_does_not_merge_when_an_older_imported_transaction_also_matches()
    {
        var inter = NewAccount("Inter");
        await SaveAsync(inter);
        await LinkThroughPluggyAsync(inter, PluggyTransaction("tx-old", -8m, Today.AddDays(-2)));
        await SaveAsync(Manual(inter, -8m, daysAgo: 1));
        var older = PluggyTransaction("tx-old", -8m, Today.AddDays(-2));
        var newer = PluggyTransaction("tx-new", -8m, Today);
        Factory.Pluggy.Reset();
        Factory.Pluggy.OnAuth()
            .On($"GET /items/{ItemId}", FakePluggy.Sample("item.json"))
            .On($"GET /accounts?itemId={ItemId}&pageSize=500&page=1", FakePluggy.Sample("accounts.json"))
            .On("GET /v2/transactions?accountId=acc-checking&dateFrom=*", $$"""{"results":[{{older}},{{newer}}],"next":null}""");
        var connectionId = await WithDbAsync(db => db.BankConnections.Select(item => item.Id).SingleAsync(CancellationToken));

        using var sync = await Client.PostAsync($"/api/bank-connections/{connectionId}/sync", null, CancellationToken);

        sync.StatusCode.Should().Be(HttpStatusCode.OK);
        (await FindAsync("tx-new")).MergedAt.Should().BeNull();
        var review = await GetReviewAsync();
        review.Ambiguous.Should().ContainSingle().Which.Imported.Should().HaveCount(2);
        review.Uncategorized.Should().BeEmpty("the transactions of a group show only there");
    }

    [Fact]
    public async Task With_two_candidates_the_import_keeps_both_and_the_review_shows_the_group()
    {
        var inter = NewAccount("Inter");
        var first = Manual(inter, -8m, daysAgo: 3);
        var second = Manual(inter, -8m, daysAgo: 2);
        await SaveAsync(inter, first, second);

        await LinkThroughPluggyAsync(inter, PluggyTransaction("tx-coffee", -8m, Today.AddDays(-2)));

        var imported = await FindAsync("tx-coffee");
        imported.MergedAt.Should().BeNull();

        var review = await GetReviewAsync();
        var group = review.Ambiguous.Should().ContainSingle().Subject;
        group.Imported.Select(item => item.Id).Should().Equal(imported.Id);
        group.Manual.Select(item => item.Id).Should().Equal(second.Id, first.Id);
        group.Manual[0].Should().BeEquivalentTo(new { AccountName = "Inter", Amount = -8m, CurrencyCode = "BRL", IsImported = false });
        review.Unmatched.Should().BeEmpty();
        review.Count.Should().Be(review.Uncategorized.Count + 1);
    }

    [Fact]
    public async Task The_review_merges_the_pair_the_user_picks()
    {
        var inter = NewAccount("Inter");
        var food = Category.Create(UserId, "Food", CategoryKind.Expense, "utensils", "#D98A1C").Value;
        var first = Manual(inter, -8m, daysAgo: 3);
        first.Categorize(food.Id);
        var second = Manual(inter, -8m, daysAgo: 2);
        var imported = Imported(inter, -8m, daysAgo: 2);
        await SaveAsync(inter, food, first, second, imported);

        using var merge = await PostAsync("/merges", new MergeRequest(first.Id, imported.Id));

        merge.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var merged = await WithDbAsync(db => db.Transactions.SingleAsync(item => item.Id == imported.Id, CancellationToken));
        merged.CategoryId.Should().Be(food.Id);
        merged.MergedAt.Should().NotBeNull();
        (await WithDbAsync(db => db.Transactions.AnyAsync(item => item.Id == first.Id, CancellationToken))).Should().BeFalse();
        (await GetReviewAsync()).Ambiguous.Should().BeEmpty();

        using var again = await PostAsync("/merges", new MergeRequest(second.Id, imported.Id));
        await again.ShouldFailAsync(HttpStatusCode.BadRequest, "review.invalid_merge");
    }

    [Fact]
    public async Task The_review_refuses_to_merge_a_pair_outside_the_rule_or_unknown()
    {
        var inter = NewAccount("Inter");
        var manual = Manual(inter, -8m, daysAgo: 6);
        var imported = Imported(inter, -8m, daysAgo: 2);
        await SaveAsync(inter, manual, imported);

        using var tooFar = await PostAsync("/merges", new MergeRequest(manual.Id, imported.Id));
        await tooFar.ShouldFailAsync(HttpStatusCode.BadRequest, "review.invalid_merge");

        using var unknown = await PostAsync("/merges", new MergeRequest(Guid.CreateVersion7(), imported.Id));
        await unknown.ShouldFailAsync(HttpStatusCode.NotFound, "transaction.not_found");
    }

    [Fact]
    public async Task A_one_to_one_pair_found_after_the_import_waits_for_the_user()
    {
        // Typed after the import, so the import could not merge it, and the review merges nothing by itself
        var inter = NewAccount("Inter");
        var imported = Imported(inter, -40m, daysAgo: 1);
        var manual = Manual(inter, -40m, daysAgo: 1);
        await SaveAsync(inter, imported, manual);

        var review = await GetReviewAsync();

        review.Ambiguous.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { Imported = new[] { new { imported.Id } }, Manual = new[] { new { manual.Id } } });
        (await WithDbAsync(db => db.Transactions.CountAsync(CancellationToken))).Should().Be(2);
    }

    [Fact]
    public async Task A_suggested_transfer_can_be_confirmed()
    {
        var inter = NewAccount("Inter");
        var nubank = NewAccount("Nubank");
        var incoming = Imported(inter, 300m, daysAgo: 1, samePerson: true);
        var outgoing = Manual(nubank, -300m, daysAgo: 3);
        await SaveAsync(inter, nubank, incoming, outgoing);

        var review = await GetReviewAsync();
        var suggestion = review.Transfers.Should().ContainSingle().Subject;
        suggestion.Outgoing.Id.Should().Be(outgoing.Id);
        suggestion.Incoming.Should().BeEquivalentTo(new { incoming.Id, AccountName = "Inter", IsImported = true });
        suggestion.SamePerson.Should().BeTrue();
        review.Uncategorized.Should().BeEmpty("the incoming side already shows as a transfer");
        review.Count.Should().Be(1);

        using var confirm = await PostAsync("/transfers", new TransferPairRequest(outgoing.Id, incoming.Id));

        confirm.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var transfer = await WithDbAsync(db => db.Transfers.SingleAsync(CancellationToken));
        transfer.Should().BeEquivalentTo(new { OutgoingTransactionId = outgoing.Id, IncomingTransactionId = incoming.Id, PaidBillId = (Guid?)null });
        (await GetReviewAsync()).Should().BeEquivalentTo(new { Transfers = Array.Empty<object>(), Uncategorized = Array.Empty<object>(), Count = 0 });

        using var again = await PostAsync("/transfers", new TransferPairRequest(outgoing.Id, incoming.Id));
        await again.ShouldFailAsync(HttpStatusCode.BadRequest, "review.invalid_pair");
    }

    [Fact]
    public async Task A_confirmed_payment_to_a_card_pays_its_oldest_open_bill()
    {
        var checking = NewAccount("Inter");
        var cardAccount = Account.Create(UserId, "Cartão", AccountType.CreditCard, "BRL", 0m).Value;
        var card = CreditCard.Create(UserId, cardAccount.Id, 5000m, closingDay: 1, dueDay: 10).Value;
        var paidBill = card.NewBill(Today.AddDays(-60));
        var openBill = card.NewBill(Today.AddDays(-30));
        var futureBill = card.NewBill(Today.AddDays(5));
        Transaction Purchase(Bill bill, decimal amount, int daysAgo)
        {
            var purchase = Manual(cardAccount, amount, daysAgo);
            purchase.AssignToBill(bill.Id);
            return purchase;
        }

        var paidOut = Manual(checking, -100m, daysAgo: 50);
        var paidIn = Manual(cardAccount, 100m, daysAgo: 50);
        var outgoing = Manual(checking, -200m, daysAgo: 2);
        var incoming = Imported(cardAccount, 200m, daysAgo: 1);
        await SaveAsync(checking, cardAccount, card, paidBill, openBill, futureBill,
            Purchase(paidBill, -100m, 70), Purchase(openBill, -200m, 40), Purchase(futureBill, -50m, 1),
            paidOut, paidIn, Transfer.Create(paidOut, paidIn, paidBill.Id).Value, outgoing, incoming);

        using var confirm = await PostAsync("/transfers", new TransferPairRequest(outgoing.Id, incoming.Id));

        confirm.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var transfer = await WithDbAsync(db => db.Transfers.SingleAsync(item => item.IncomingTransactionId == incoming.Id, CancellationToken));
        transfer.PaidBillId.Should().Be(openBill.Id, "the older bill is paid and the newer one has not closed");
    }

    [Fact]
    public async Task Every_possible_transfer_shows_and_an_invalid_pair_is_refused()
    {
        var inter = NewAccount("Inter");
        var nubank = NewAccount("Nubank");
        var wise = NewAccount("Wise", currency: "USD");
        var outgoing = Imported(inter, -300m, daysAgo: 4);
        var first = Imported(nubank, 300m, daysAgo: 2);
        var second = Manual(nubank, 300m, daysAgo: 1);
        var tooLate = Imported(nubank, 300m, daysAgo: 0);
        var otherCurrency = Imported(wise, 300m, daysAgo: 4);
        await SaveAsync(inter, nubank, wise, outgoing, first, second, tooLate, otherCurrency);

        var review = await GetReviewAsync();

        review.Transfers.Select(item => (item.Outgoing.Id, item.Incoming.Id)).Should().Equal(
            (outgoing.Id, second.Id), (outgoing.Id, first.Id));
        using var invalid = await PostAsync("/transfers", new TransferPairRequest(outgoing.Id, tooLate.Id));
        await invalid.ShouldFailAsync(HttpStatusCode.BadRequest, "review.invalid_pair");
        using var reversed = await PostAsync("/transfers", new TransferPairRequest(first.Id, outgoing.Id));
        await reversed.ShouldFailAsync(HttpStatusCode.BadRequest, "review.invalid_pair");
    }

    [Fact]
    public async Task A_dismissed_transfer_stops_showing_and_dismissing_twice_is_fine()
    {
        var inter = NewAccount("Inter");
        var nubank = NewAccount("Nubank");
        var incoming = Imported(inter, 300m, daysAgo: 1);
        var outgoing = Manual(nubank, -300m, daysAgo: 1);
        await SaveAsync(inter, nubank, incoming, outgoing);

        using var first = await PostAsync("/transfers/dismiss", new TransferPairRequest(outgoing.Id, incoming.Id));
        using var second = await PostAsync("/transfers/dismiss", new TransferPairRequest(outgoing.Id, incoming.Id));

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await WithDbAsync(db => db.DismissedTransfers.CountAsync(CancellationToken))).Should().Be(1);
        var review = await GetReviewAsync();
        review.Transfers.Should().BeEmpty();
        review.Uncategorized.Select(item => item.Id).Should().Equal(incoming.Id);

        using var confirm = await PostAsync("/transfers", new TransferPairRequest(outgoing.Id, incoming.Id));
        await confirm.ShouldFailAsync(HttpStatusCode.BadRequest, "review.invalid_pair");
    }

    [Fact]
    public async Task A_manual_transaction_without_a_pair_shows_after_five_days_until_kept()
    {
        var inter = await LinkedAccountAsync();
        var notLinked = NewAccount("Wallet");
        var old = Manual(inter, -25m, daysAgo: 5);
        var recent = Manual(inter, -25m, daysAgo: 4);
        var beforeHistory = Manual(inter, -25m, daysAgo: 400);
        var inWallet = Manual(notLinked, -25m, daysAgo: 10);
        var imported = Imported(inter, -99m, daysAgo: 10);
        await SaveAsync(notLinked, old, recent, beforeHistory, inWallet, imported);

        (await GetReviewAsync()).Unmatched.Select(item => item.Id).Should().Equal(old.Id);

        using var keep = await PostAsync($"/unmatched/{old.Id}/keep");
        keep.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetReviewAsync()).Unmatched.Should().BeEmpty();

        using var keepImported = await PostAsync($"/unmatched/{imported.Id}/keep");
        await keepImported.ShouldFailAsync(HttpStatusCode.BadRequest, "review.not_manual");
        using var keepInWallet = await PostAsync($"/unmatched/{inWallet.Id}/keep");
        await keepInWallet.ShouldFailAsync(HttpStatusCode.BadRequest, "review.not_manual");
        using var keepUnknown = await PostAsync($"/unmatched/{Guid.CreateVersion7()}/keep");
        await keepUnknown.ShouldFailAsync(HttpStatusCode.NotFound, "transaction.not_found");
    }

    [Fact]
    public async Task The_review_never_shows_the_transactions_of_another_user()
    {
        var otherUser = await CreateOtherUserAsync();
        var mine = NewAccount("Inter");
        var myImported = Imported(mine, 300m, daysAgo: 1);
        var theirs = await LinkedAccountAsync(otherUser);
        var theirOtherAccount = NewAccount("Nubank", otherUser);
        var theirUncategorized = Imported(theirs, -10m, daysAgo: 1);
        var theirOutgoing = Manual(theirOtherAccount, -300m, daysAgo: 1);
        var theirManual = Manual(theirs, -77m, daysAgo: 10);
        var theirCandidate = Manual(theirs, -10m, daysAgo: 1);
        await SaveAsync(mine, myImported, theirOtherAccount, theirUncategorized, theirOutgoing, theirManual, theirCandidate);

        var review = await GetReviewAsync();

        review.Should().BeEquivalentTo(new
        {
            Uncategorized = new[] { new { myImported.Id } },
            Transfers = Array.Empty<object>(),
            Ambiguous = Array.Empty<object>(),
            Unmatched = Array.Empty<object>(),
            Count = 1,
        });

        using var merge = await PostAsync("/merges", new MergeRequest(theirCandidate.Id, theirUncategorized.Id));
        await merge.ShouldFailAsync(HttpStatusCode.NotFound, "transaction.not_found");
        using var confirm = await PostAsync("/transfers", new TransferPairRequest(theirOutgoing.Id, myImported.Id));
        await confirm.ShouldFailAsync(HttpStatusCode.NotFound, "transaction.not_found");
        using var dismiss = await PostAsync("/transfers/dismiss", new TransferPairRequest(theirOutgoing.Id, myImported.Id));
        await dismiss.ShouldFailAsync(HttpStatusCode.NotFound, "transaction.not_found");
        using var keep = await PostAsync($"/unmatched/{theirManual.Id}/keep");
        await keep.ShouldFailAsync(HttpStatusCode.NotFound, "transaction.not_found");
    }

    [Fact]
    public async Task The_review_never_shows_deleted_transactions()
    {
        var inter = await LinkedAccountAsync();
        var nubank = NewAccount("Nubank");
        var uncategorized = Imported(inter, -10m, daysAgo: 1);
        var incoming = Imported(inter, 300m, daysAgo: 1);
        var outgoing = Manual(nubank, -300m, daysAgo: 1);
        var unmatched = Manual(inter, -77m, daysAgo: 10);
        var candidate = Manual(inter, -10m, daysAgo: 1);
        await SaveAsync(nubank, uncategorized, incoming, outgoing, unmatched, candidate);

        // The transfer, the group of -10 and the unmatched one; the uncategorized -10 shows only in its group
        (await GetReviewAsync()).Count.Should().Be(3);

        foreach (var id in new[] { uncategorized.Id, outgoing.Id, unmatched.Id, candidate.Id })
        {
            using var delete = await Client.DeleteAsync($"/api/transactions/{id}", CancellationToken);
            delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        var review = await GetReviewAsync();
        review.Should().BeEquivalentTo(new
        {
            Uncategorized = new[] { new { incoming.Id } },
            Transfers = Array.Empty<object>(),
            Ambiguous = Array.Empty<object>(),
            Unmatched = Array.Empty<object>(),
            Count = 1,
        });
    }
}
