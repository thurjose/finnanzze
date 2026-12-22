using System.Net;
using AwesomeAssertions;
using Finnanzze.Api.Features.Rules;
using Finnanzze.Api.IntegrationTests.Pluggy;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Rules;
using Finnanzze.Domain.Transactions;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Rules;

public sealed class TransactionCategorizerTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string CategoriesRoute = "GET /categories?pageSize=500&page=1";

    private static Guid Default(IReadOnlyList<Category> categories, string icon) => categories.Single(category => category.Icon == icon).Id;

    private static Transaction Imported(Guid accountId, string description, string? pluggyCategoryId) =>
        Transaction.CreateImported(
            UserId,
            accountId,
            new ImportedData("tx-1", -42m, new DateOnly(2026, 12, 10), description, false, null, false, pluggyCategoryId)).Value;

    private static CategoryRule Rule(Guid userId, Guid categoryId, string contains) =>
        CategoryRule.Create(userId, 0, new CategoryRuleData(categoryId, contains, null, null, null, null, null, null)).Value;

    private async Task<CategoryChooser> LoadAsync()
    {
        CategoryChooser? chooser = null;
        await RunAsync<TransactionCategorizer>(async categorizer => chooser = await categorizer.LoadAsync(CancellationToken));
        return chooser!;
    }

    private async Task<(IReadOnlyList<Category> Categories, Account Account)> SeedAsync()
    {
        var categories = DefaultCategories.CreateFor(UserId, "pt-BR");
        var account = Account.Create(UserId, "Inter", AccountType.Checking, "BRL", 0m).Value;
        await SaveAsync([.. categories, account]);
        return (categories, account);
    }

    [Fact]
    public async Task A_rule_beats_the_mapping_and_the_mapping_beats_the_suggestion()
    {
        var (categories, account) = await SeedAsync();
        await SaveAsync(
            Rule(UserId, Default(categories, "receipt"), "posto"),
            CategoryMapping.Create(UserId, "08010000", Default(categories, "repeat")),
            CategoryMapping.Create(UserId, "05070000", null));
        Factory.Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        var chooser = await LoadAsync();

        chooser.For(Imported(account.Id, "Posto Ipiranga", "19100100")).Should().Be(Default(categories, "receipt"));
        chooser.For(Imported(account.Id, "Gas", "19100100")).Should().Be(Default(categories, "car"), "the suggestion of the top category applies");
        chooser.For(Imported(account.Id, "Loja", "08010000")).Should().Be(Default(categories, "repeat"));
        chooser.For(Imported(account.Id, "Loja", "08000000")).Should().Be(Default(categories, "shopping-bag"));
        chooser.For(Imported(account.Id, "Pix", "05070000")).Should().BeNull("a mapping without a category sends to the review");
        chooser.For(Imported(account.Id, "Pix", null)).Should().BeNull();
    }

    [Fact]
    public async Task When_Pluggy_fails_the_rules_and_the_exact_mappings_still_apply()
    {
        var (categories, account) = await SeedAsync();
        await SaveAsync(
            Rule(UserId, Default(categories, "receipt"), "posto"),
            CategoryMapping.Create(UserId, "08010000", Default(categories, "repeat")));
        Factory.Pluggy.OnAuth().On(CategoriesRoute, """{"codeDescription":"FORBIDDEN"}""", HttpStatusCode.Forbidden);

        var chooser = await LoadAsync();

        chooser.For(Imported(account.Id, "Posto Ipiranga", "19100100")).Should().Be(Default(categories, "receipt"));
        chooser.For(Imported(account.Id, "Loja", "08010000")).Should().Be(Default(categories, "repeat"));
        chooser.For(Imported(account.Id, "Loja", "08000000")).Should().BeNull("without the tree there is no suggestion");
        Factory.Logs.AllText.Should().Contain("Pluggy's categories could not be read");
    }

    [Fact]
    public async Task The_rules_mappings_and_categories_of_another_user_are_never_used()
    {
        var (_, account) = await SeedAsync();
        var otherUser = await CreateOtherUserAsync();
        var theirs = DefaultCategories.CreateFor(otherUser, "en");
        await SaveAsync([.. theirs]);
        await SaveAsync(
            Rule(otherUser, theirs[0].Id, "posto"),
            CategoryMapping.Create(otherUser, "05070000", theirs[0].Id));
        Factory.Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        var chooser = await LoadAsync();

        chooser.For(Imported(account.Id, "Posto Ipiranga", "05070000")).Should().BeNull();
    }

    [Fact]
    public async Task A_rule_to_a_deleted_category_is_ignored()
    {
        var (categories, account) = await SeedAsync();
        var category = categories.Single(item => item.Icon == "receipt");
        await SaveAsync(Rule(UserId, category.Id, "posto"));
        await WithDbAsync(db =>
        {
            db.Attach(category);
            db.Remove(category);
            return db.SaveChangesAsync(CancellationToken);
        });
        Factory.Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        var chooser = await LoadAsync();

        chooser.For(Imported(account.Id, "Posto Ipiranga", "19100100")).Should().Be(Default(categories, "car"));
    }
}
