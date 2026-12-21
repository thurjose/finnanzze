using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Rules;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Rules;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Rules;

public sealed class CategoryRulesApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/category-rules";
    private static readonly DateOnly Day = new(2026, 12, 10);

    private async Task<(Category Food, Category Other, Account Account)> SeedAsync()
    {
        var food = Category.Create(UserId, "Food", CategoryKind.Expense, "utensils", "#D98A1C").Value;
        var other = Category.Create(UserId, "Other", CategoryKind.Expense, "ellipsis", "#8A8F9C").Value;
        var account = Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 0m).Value;
        await SaveAsync(food, other, account);
        return (food, other, account);
    }

    private async Task<SavedCategoryRuleResponse> CreateAsync(object request)
    {
        using var response = await Client.PostAsJsonAsync(Url, request, CancellationToken);
        return await response.ReadAsync<SavedCategoryRuleResponse>(HttpStatusCode.Created);
    }

    private async Task<IReadOnlyList<CategoryRuleResponse>> ListAsync()
    {
        using var response = await Client.GetAsync(Url, CancellationToken);
        return await response.ReadAsync<IReadOnlyList<CategoryRuleResponse>>(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_rule_is_created_listed_changed_and_deleted()
    {
        var (food, other, account) = await SeedAsync();

        var created = await CreateAsync(new
        {
            categoryId = food.Id,
            descriptionContains = " Padaria ",
            counterpartDocument = "12.345.678/0001-99",
            accountId = account.Id,
            direction = "expense",
            minAmount = 1.5m,
            maxAmount = 80m,
        });

        created.Rule.Should().BeEquivalentTo(new
        {
            CategoryId = food.Id,
            Position = 0,
            DescriptionContains = "Padaria",
            DescriptionStartsWith = (string?)null,
            CounterpartDocument = "12345678000199",
            AccountId = account.Id,
            Direction = RuleDirection.Expense,
            MinAmount = 1.5m,
            MaxAmount = 80m,
        });
        (await ListAsync()).Should().ContainSingle().Which.Should().BeEquivalentTo(created.Rule);

        using var update = await Client.PutAsJsonAsync(
            $"{Url}/{created.Rule.Id}", new { categoryId = other.Id, descriptionStartsWith = "Uber" }, CancellationToken);
        var updated = await update.ReadAsync<SavedCategoryRuleResponse>(HttpStatusCode.OK);
        updated.Rule.Should().BeEquivalentTo(new
        {
            created.Rule.Id,
            CategoryId = other.Id,
            DescriptionContains = (string?)null,
            DescriptionStartsWith = "Uber",
            AccountId = (Guid?)null,
            MinAmount = (decimal?)null,
        });

        using var delete = await Client.DeleteAsync($"{Url}/{created.Rule.Id}", CancellationToken);
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ListAsync()).Should().BeEmpty();
        (await WithDbAsync(db => db.CategoryRules.IgnoreQueryFilters(["SoftDelete"]).CountAsync(CancellationToken)))
            .Should().Be(1, "the rule is soft deleted");
    }

    [Fact]
    public async Task An_unknown_rule_cannot_be_changed_nor_deleted()
    {
        var (food, _, _) = await SeedAsync();

        using var update = await Client.PutAsJsonAsync(
            $"{Url}/{Guid.CreateVersion7()}", new { categoryId = food.Id, descriptionContains = "x" }, CancellationToken);
        await update.ShouldFailAsync(HttpStatusCode.NotFound, "rule.not_found");

        using var delete = await Client.DeleteAsync($"{Url}/{Guid.CreateVersion7()}", CancellationToken);
        await delete.ShouldFailAsync(HttpStatusCode.NotFound, "rule.not_found");
    }

    [Fact]
    public async Task A_new_rule_goes_to_the_top_of_the_list()
    {
        var (food, other, _) = await SeedAsync();

        var older = await CreateAsync(new { categoryId = food.Id, descriptionContains = "padaria" });
        var newer = await CreateAsync(new { categoryId = other.Id, descriptionContains = "padaria sao joao" });

        var rules = await ListAsync();
        rules.Select(rule => (rule.Id, rule.Position)).Should().Equal((newer.Rule.Id, 0), (older.Rule.Id, 1));
    }

    [Fact]
    public async Task The_rules_can_be_put_in_a_new_order()
    {
        var (food, _, _) = await SeedAsync();
        var first = await CreateAsync(new { categoryId = food.Id, descriptionContains = "a" });
        var second = await CreateAsync(new { categoryId = food.Id, descriptionContains = "b" });
        var third = await CreateAsync(new { categoryId = food.Id, descriptionContains = "c" });

        using var response = await Client.PutAsJsonAsync(
            $"{Url}/order", new { ids = new[] { first.Rule.Id, second.Rule.Id, third.Rule.Id } }, CancellationToken);

        var rules = await response.ReadAsync<IReadOnlyList<CategoryRuleResponse>>(HttpStatusCode.OK);
        rules.Select(rule => (rule.Id, rule.Position)).Should().Equal((first.Rule.Id, 0), (second.Rule.Id, 1), (third.Rule.Id, 2));
    }

    [Fact]
    public async Task A_new_order_must_list_every_rule_once()
    {
        var (food, _, _) = await SeedAsync();
        var first = await CreateAsync(new { categoryId = food.Id, descriptionContains = "a" });
        var second = await CreateAsync(new { categoryId = food.Id, descriptionContains = "b" });

        Guid[][] invalid =
        [
            [first.Rule.Id],
            [first.Rule.Id, first.Rule.Id],
            [first.Rule.Id, second.Rule.Id, Guid.CreateVersion7()],
            [first.Rule.Id, Guid.CreateVersion7()],
        ];

        foreach (var ids in invalid)
        {
            using var response = await Client.PutAsJsonAsync($"{Url}/order", new { ids }, CancellationToken);
            await response.ShouldFailAsync(HttpStatusCode.BadRequest, "rule.invalid_order");
        }

        (await ListAsync()).Select(rule => rule.Id).Should().Equal(second.Rule.Id, first.Rule.Id);
    }

    [Fact]
    public async Task The_category_and_the_account_must_exist()
    {
        var (food, _, _) = await SeedAsync();

        using var category = await Client.PostAsJsonAsync(
            Url, new { categoryId = Guid.CreateVersion7(), descriptionContains = "x" }, CancellationToken);
        await category.ShouldFailAsync(HttpStatusCode.NotFound, "rule.category_not_found");

        using var account = await Client.PostAsJsonAsync(
            Url, new { categoryId = food.Id, accountId = Guid.CreateVersion7() }, CancellationToken);
        await account.ShouldFailAsync(HttpStatusCode.NotFound, "rule.account_not_found");
    }

    [Fact]
    public async Task A_rule_needs_a_condition_and_valid_fields()
    {
        var (food, _, _) = await SeedAsync();

        using var empty = await Client.PostAsJsonAsync(Url, new { categoryId = food.Id, descriptionContains = "  " }, CancellationToken);
        await empty.ShouldFailAsync(HttpStatusCode.BadRequest, "rule.no_condition");

        using var document = await Client.PostAsJsonAsync(Url, new { categoryId = food.Id, counterpartDocument = "123" }, CancellationToken);
        await document.ShouldRejectFieldAsync("counterpartDocument", "rule.invalid_document");

        using var range = await Client.PostAsJsonAsync(Url, new { categoryId = food.Id, minAmount = 10m, maxAmount = 5m }, CancellationToken);
        await range.ShouldRejectFieldAsync("maxAmount", "rule.invalid_amount_range");

        using var text = await Client.PostAsJsonAsync(
            Url, new { categoryId = food.Id, descriptionContains = new string('a', CategoryRule.TextMaxLength + 1) }, CancellationToken);
        await text.ShouldRejectFieldAsync("descriptionContains", "rule.invalid_text");
    }

    [Fact]
    public async Task A_new_rule_categorizes_only_the_transactions_without_a_category()
    {
        var (food, other, account) = await SeedAsync();
        var savings = Account.Create(UserId, "Savings", AccountType.Savings, "BRL", 0m).Value;
        var uncategorized = Transaction.Create(UserId, account.Id, -25m, Day, "PADARIA SAO JOAO").Value;
        var chosen = Transaction.Create(UserId, account.Id, -30m, Day, "Padaria São João").Value;
        chosen.Categorize(other.Id);
        var notMatching = Transaction.Create(UserId, account.Id, -40m, Day, "Mercado").Value;
        var outgoing = Transaction.Create(UserId, account.Id, -100m, Day, "Padaria transfer").Value;
        var incoming = Transaction.Create(UserId, savings.Id, 100m, Day, "Padaria transfer").Value;
        await SaveAsync(savings, uncategorized, chosen, notMatching, outgoing, incoming);
        await SaveAsync(Transfer.Create(outgoing, incoming).Value);

        var created = await CreateAsync(new { categoryId = food.Id, descriptionContains = "padaria" });

        created.Categorized.Should().Be(1);
        var categories = await WithDbAsync(db => db.Transactions.ToDictionaryAsync(item => item.Id, item => item.CategoryId, CancellationToken));
        categories[uncategorized.Id].Should().Be(food.Id);
        categories[chosen.Id].Should().Be(other.Id, "a chosen category never changes");
        categories[notMatching.Id].Should().BeNull();
        categories[outgoing.Id].Should().BeNull("a side of a transfer is not income nor expense");
        categories[incoming.Id].Should().BeNull();
    }

    [Fact]
    public async Task A_changed_rule_categorizes_the_transactions_without_a_category()
    {
        var (food, _, account) = await SeedAsync();
        var created = await CreateAsync(new { categoryId = food.Id, descriptionContains = "ifood" });
        var transaction = Transaction.Create(UserId, account.Id, -25m, Day, "Uber Eats").Value;
        await SaveAsync(transaction);

        using var response = await Client.PutAsJsonAsync(
            $"{Url}/{created.Rule.Id}", new { categoryId = food.Id, descriptionStartsWith = "uber eats" }, CancellationToken);

        (await response.ReadAsync<SavedCategoryRuleResponse>(HttpStatusCode.OK)).Categorized.Should().Be(1);
        var saved = await WithDbAsync(db => db.Transactions.SingleAsync(item => item.Id == transaction.Id, CancellationToken));
        saved.CategoryId.Should().Be(food.Id);
    }

    [Fact]
    public async Task The_rules_categories_accounts_and_transactions_of_another_user_are_never_used()
    {
        var (food, _, _) = await SeedAsync();
        var otherUser = await CreateOtherUserAsync();
        var theirCategory = Category.Create(otherUser, "Theirs", CategoryKind.Expense, "utensils", "#D98A1C").Value;
        var theirAccount = Account.Create(otherUser, "Theirs", AccountType.Checking, "BRL", 0m).Value;
        var theirTransaction = Transaction.Create(otherUser, theirAccount.Id, -10m, Day, "Padaria").Value;
        await SaveAsync(theirCategory, theirAccount, theirTransaction);
        var theirRule = CategoryRule.Create(
            otherUser, 0, new CategoryRuleData(theirCategory.Id, "padaria", null, null, null, null, null, null)).Value;
        await SaveAsync(theirRule);

        (await ListAsync()).Should().BeEmpty();

        using var category = await Client.PostAsJsonAsync(
            Url, new { categoryId = theirCategory.Id, descriptionContains = "x" }, CancellationToken);
        await category.ShouldFailAsync(HttpStatusCode.NotFound, "rule.category_not_found");

        using var account = await Client.PostAsJsonAsync(
            Url, new { categoryId = food.Id, accountId = theirAccount.Id }, CancellationToken);
        await account.ShouldFailAsync(HttpStatusCode.NotFound, "rule.account_not_found");

        using var update = await Client.PutAsJsonAsync(
            $"{Url}/{theirRule.Id}", new { categoryId = food.Id, descriptionContains = "x" }, CancellationToken);
        await update.ShouldFailAsync(HttpStatusCode.NotFound, "rule.not_found");

        var mine = await CreateAsync(new { categoryId = food.Id, descriptionContains = "padaria" });
        mine.Categorized.Should().Be(0);

        using var order = await Client.PutAsJsonAsync($"{Url}/order", new { ids = new[] { mine.Rule.Id, theirRule.Id } }, CancellationToken);
        await order.ShouldFailAsync(HttpStatusCode.BadRequest, "rule.invalid_order");

        var theirs = await WithDbAsync(db => db.CategoryRules.IgnoreQueryFilters().SingleAsync(rule => rule.Id == theirRule.Id, CancellationToken));
        theirs.Position.Should().Be(0, "a new rule only moves down the rules of its user");
        var transaction = await WithDbAsync(db => db.Transactions.IgnoreQueryFilters().SingleAsync(item => item.Id == theirTransaction.Id, CancellationToken));
        transaction.CategoryId.Should().BeNull();
    }
}
