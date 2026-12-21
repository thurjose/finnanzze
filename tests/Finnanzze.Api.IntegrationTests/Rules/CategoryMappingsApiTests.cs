using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Api.Features.Rules;
using Finnanzze.Api.IntegrationTests.Features;
using Finnanzze.Api.IntegrationTests.Pluggy;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Rules;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Rules;

public sealed class CategoryMappingsApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/category-mappings";
    private const string CategoriesRoute = "GET /categories?pageSize=500&page=1";

    private FakePluggy Pluggy => Factory.Pluggy;

    private async Task<IReadOnlyList<Category>> SeedDefaultsAsync()
    {
        var categories = DefaultCategories.CreateFor(UserId, "pt-BR");
        await SaveAsync([.. categories]);
        return categories;
    }

    private static Guid Default(IReadOnlyList<Category> categories, string icon) => categories.Single(category => category.Icon == icon).Id;

    private async Task<IReadOnlyList<CategoryMappingResponse>> ListAsync()
    {
        using var response = await Client.GetAsync(Url, CancellationToken);
        return await response.ReadAsync<IReadOnlyList<CategoryMappingResponse>>(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_list_has_every_Pluggy_category_with_its_suggestion_or_the_user_choice()
    {
        var categories = await SeedDefaultsAsync();
        await SaveAsync(CategoryMapping.Create(UserId, "01000000", Default(categories, "briefcase")));
        Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        var mappings = await ListAsync();

        mappings.Select(mapping => mapping.PluggyCategoryId).Should().Equal(
            "01000000", "01010000", "05000000", "05070000", "08000000", "08010000", "19000000", "19100000", "19100100");
        mappings.Single(mapping => mapping.PluggyCategoryId == "08000000").Should().BeEquivalentTo(new CategoryMappingResponse(
            "08000000", "Compras", "Shopping", null, Default(categories, "shopping-bag"), IsSuggestion: true));
        mappings.Single(mapping => mapping.PluggyCategoryId == "08010000").Should().BeEquivalentTo(new CategoryMappingResponse(
            "08010000", "Compras online", "Online shopping", "08000000", Default(categories, "shopping-bag"), IsSuggestion: true));
        mappings.Single(mapping => mapping.PluggyCategoryId == "19100100").Should().BeEquivalentTo(new
        {
            NamePortuguese = "Gas stations",
            ParentId = "19100000",
            CategoryId = Default(categories, "car"),
            IsSuggestion = true,
        });
        mappings.Single(mapping => mapping.PluggyCategoryId == "01000000").Should().BeEquivalentTo(new
        {
            CategoryId = Default(categories, "briefcase"),
            IsSuggestion = false,
        });
        mappings.Single(mapping => mapping.PluggyCategoryId == "01010000").Should().BeEquivalentTo(new
        {
            CategoryId = Default(categories, "briefcase"),
            IsSuggestion = true,
        });
        mappings.Single(mapping => mapping.PluggyCategoryId == "05070000").Should().BeEquivalentTo(new
        {
            CategoryId = (Guid?)null,
            IsSuggestion = false,
        });
    }

    [Fact]
    public async Task The_tree_is_read_from_Pluggy_once_and_kept()
    {
        await SeedDefaultsAsync();
        Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        await ListAsync();
        await ListAsync();

        Pluggy.Requests.Count(request => request.Route.StartsWith("GET /categories", StringComparison.Ordinal)).Should().Be(1);
    }

    [Fact]
    public async Task The_tree_is_read_page_by_page()
    {
        Pluggy.OnAuth()
            .On(CategoriesRoute, """{"page":1,"total":2,"totalPages":2,"results":[{"id":"01000000","description":"Income"}]}""")
            .On("GET /categories?pageSize=500&page=2", """{"page":2,"total":2,"totalPages":2,"results":[{"id":"01010000","description":"Salary","parentId":"01000000"}]}""");

        var mappings = await ListAsync();

        mappings.Select(mapping => (mapping.PluggyCategoryId, mapping.NamePortuguese, mapping.ParentId))
            .Should().Equal(("01000000", "Income", null), ("01010000", "Salary", "01000000"));
    }

    [Fact]
    public async Task A_mapping_is_created_then_changed_and_can_send_to_the_review()
    {
        var categories = await SeedDefaultsAsync();
        Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        using var create = await Client.PutAsJsonAsync(
            $"{Url}/05070000", new { categoryId = Default(categories, "arrow-down-left") }, CancellationToken);
        (await create.ReadAsync<CategoryMappingResponse>(HttpStatusCode.OK)).Should().BeEquivalentTo(new
        {
            PluggyCategoryId = "05070000",
            CategoryId = Default(categories, "arrow-down-left"),
            IsSuggestion = false,
        });

        using var review = await Client.PutAsJsonAsync($"{Url}/08000000", new { categoryId = (Guid?)null }, CancellationToken);
        (await review.ReadAsync<CategoryMappingResponse>(HttpStatusCode.OK)).Should().BeEquivalentTo(new
        {
            CategoryId = (Guid?)null,
            IsSuggestion = false,
        });

        using var change = await Client.PutAsJsonAsync(
            $"{Url}/05070000", new { categoryId = Default(categories, "ellipsis") }, CancellationToken);
        change.StatusCode.Should().Be(HttpStatusCode.OK);

        var rows = await WithDbAsync(db => db.CategoryMappings.OrderBy(mapping => mapping.PluggyCategoryId)
            .Select(mapping => new { mapping.PluggyCategoryId, mapping.CategoryId }).ToListAsync(CancellationToken));
        rows.Should().BeEquivalentTo(
            [new { PluggyCategoryId = "05070000", CategoryId = (Guid?)Default(categories, "ellipsis") }, new { PluggyCategoryId = "08000000", CategoryId = (Guid?)null }],
            options => options.WithStrictOrdering());
        (await ListAsync()).Single(mapping => mapping.PluggyCategoryId == "08010000").CategoryId
            .Should().BeNull("the child follows its parent to the review");
    }

    [Fact]
    public async Task Only_a_known_Pluggy_category_and_a_category_of_the_user_can_be_mapped()
    {
        await SeedDefaultsAsync();
        var otherUser = await CreateOtherUserAsync();
        var theirCategory = Category.Create(otherUser, "Theirs", CategoryKind.Expense, "utensils", "#D98A1C").Value;
        await SaveAsync(theirCategory);
        Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        using var unknown = await Client.PutAsJsonAsync($"{Url}/99999999", new { categoryId = (Guid?)null }, CancellationToken);
        await unknown.ShouldFailAsync(HttpStatusCode.NotFound, "rule.mapping_not_found");

        using var missing = await Client.PutAsJsonAsync($"{Url}/08000000", new { categoryId = Guid.CreateVersion7() }, CancellationToken);
        await missing.ShouldFailAsync(HttpStatusCode.NotFound, "rule.category_not_found");

        using var theirs = await Client.PutAsJsonAsync($"{Url}/08000000", new { categoryId = theirCategory.Id }, CancellationToken);
        await theirs.ShouldFailAsync(HttpStatusCode.NotFound, "rule.category_not_found");
    }

    [Fact]
    public async Task The_mappings_and_categories_of_another_user_are_never_used()
    {
        var categories = await SeedDefaultsAsync();
        var otherUser = await CreateOtherUserAsync();
        var theirs = DefaultCategories.CreateFor(otherUser, "en");
        await SaveAsync([.. theirs]);
        await SaveAsync(CategoryMapping.Create(otherUser, "05070000", theirs[0].Id));
        Pluggy.OnAuth().On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        var mappings = await ListAsync();

        mappings.Single(mapping => mapping.PluggyCategoryId == "05070000").CategoryId.Should().BeNull();
        mappings.Single(mapping => mapping.PluggyCategoryId == "08000000").CategoryId.Should().Be(Default(categories, "shopping-bag"));
        mappings.Where(mapping => mapping.CategoryId is not null).Select(mapping => mapping.CategoryId!.Value)
            .Should().NotIntersectWith(theirs.Select(category => category.Id));
    }

    [Fact]
    public async Task A_failure_at_Pluggy_is_a_conflict_and_is_not_kept()
    {
        await SeedDefaultsAsync();
        Pluggy.OnAuth()
            .On(CategoriesRoute, """{"codeDescription":"FORBIDDEN"}""", HttpStatusCode.Forbidden)
            .On(CategoriesRoute, FakePluggy.Sample("categories.json"));

        using var failed = await Client.GetAsync(Url, CancellationToken);
        await failed.ShouldFailAsync(HttpStatusCode.Conflict, "sync.import_failed");

        using var update = await Client.PutAsJsonAsync($"{Url}/08000000", new { categoryId = (Guid?)null }, CancellationToken);
        update.StatusCode.Should().Be(HttpStatusCode.OK, "the failure was not kept in memory");
    }

    [Fact]
    public async Task Without_Pluggy_credentials_the_mappings_are_not_available()
    {
        await using var instance = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<PluggyOptions>(options => options.ClientSecret = null)));
        using var client = CreateBrowser(instance);
        await SignInAsync(client, ApiFactory.Email);

        using var list = await client.GetAsync(Url, CancellationToken);
        await list.ShouldFailAsync(HttpStatusCode.Conflict, "sync.not_configured");

        using var update = await client.PutAsJsonAsync($"{Url}/08000000", new { categoryId = (Guid?)null }, CancellationToken);
        await update.ShouldFailAsync(HttpStatusCode.Conflict, "sync.not_configured");
        Pluggy.Requests.Should().BeEmpty();
    }
}
