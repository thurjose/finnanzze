using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Categories;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Rules;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using CategoryMapping = Finnanzze.Domain.Rules.CategoryMapping;

namespace Finnanzze.Api.IntegrationTests.Features;

public sealed class CategoriesApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/categories";

    [Fact]
    public async Task Category_CanBeCreatedReadAndUpdated()
    {
        var created = await CreateAsync();

        using var update = await Client.PutAsJsonAsync(
            $"{Url}/{created.Id}", new { name = "Home", icon = "house", color = "#5A6B85" }, CancellationToken);

        (await update.ReadAsync<CategoryResponse>(HttpStatusCode.OK)).Name.Should().Be("Home");
        var list = await Client.GetFromJsonAsync<CategoryResponse[]>(Url, ApiAssertions.Json, CancellationToken);
        list.Should().ContainSingle().Which.Icon.Should().Be("house");
    }

    [Fact]
    public async Task Delete_LeavesTheTransactionsWithoutCategory()
    {
        var category = await CreateAsync();
        var account = Account.Create(UserId, "Bank", AccountType.Checking, "BRL", 0m).Value;
        var transaction = Transaction.Create(UserId, account.Id, -10m, new(2026, 12, 2), "Lunch").Value;
        transaction.Categorize(category.Id);
        await SaveAsync(account, transaction);

        using var response = await Client.DeleteAsync($"{Url}/{category.Id}", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await WithDbAsync(db => db.Transactions.SingleAsync(CancellationToken))).CategoryId.Should().BeNull();
    }

    [Fact]
    public async Task Delete_RemovesItsRules_AndSendsItsPluggyCategoriesToTheReview()
    {
        var category = await CreateAsync();
        var other = await CreateAsync();
        var rule = CategoryRule.Create(UserId, 0, new CategoryRuleData(category.Id, "ifood", null, null, null, null, null, null)).Value;
        var otherRule = CategoryRule.Create(UserId, 1, new CategoryRuleData(other.Id, "uber", null, null, null, null, null, null)).Value;
        await SaveAsync(rule, otherRule, CategoryMapping.Create(UserId, "05000000", category.Id), CategoryMapping.Create(UserId, "06000000", other.Id));

        using var response = await Client.DeleteAsync($"{Url}/{category.Id}", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await WithDbAsync(db => db.CategoryRules.Select(item => item.Id).ToListAsync(CancellationToken))).Should().Equal(otherRule.Id);
        (await WithDbAsync(db => db.CategoryMappings.OrderBy(item => item.PluggyCategoryId)
                .Select(item => item.CategoryId).ToListAsync(CancellationToken)))
            .Should().Equal(null, other.Id);
    }

    [Theory]
    [InlineData("Utensils!", "#D98A1C", "icon", "category.invalid_icon")]
    [InlineData("utensils", "red", "color", "category.invalid_color")]
    public async Task Create_WithInvalidField_SaysWhichOne(string icon, string color, string field, string code)
    {
        using var response = await Client.PostAsJsonAsync(
            Url, new { name = "Food", kind = "expense", icon, color }, CancellationToken);

        await response.ShouldRejectFieldAsync(field, code);
    }

    private async Task<CategoryResponse> CreateAsync()
    {
        using var response = await Client.PostAsJsonAsync(
            Url, new { name = "Food", kind = "expense", icon = "utensils", color = "#D98A1C" }, CancellationToken);
        return await response.ReadAsync<CategoryResponse>(HttpStatusCode.Created);
    }
}
