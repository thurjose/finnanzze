using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Features.Preferences;
using Finnanzze.Api.Features.QuickText;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Preferences;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Features;

public sealed class PreferencesAndQuickTextApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Preferences_StartWithDefaults_AndAreSavedPerUser()
    {
        (await GetAsync(Client)).Should().Be(new PreferencesDto(ThemePreference.Auto, BrandColor.Indigo, LanguagePreference.Auto));

        using var first = await Client.PutAsJsonAsync("/api/preferences", new { theme = "dark", color = "plum", language = "english" }, CancellationToken);
        using var second = await Client.PutAsJsonAsync("/api/preferences", new { theme = "light", color = "plum", language = "english" }, CancellationToken);

        (await second.ReadAsync<PreferencesDto>(HttpStatusCode.OK)).Theme.Should().Be(ThemePreference.Light);
        (await GetAsync(Client)).Should().Be(new PreferencesDto(ThemePreference.Light, BrandColor.Plum, LanguagePreference.English));

        await CreateOtherUserAsync("other@finnanzze.example");
        using var other = Factory.CreateBrowser();
        await SignInAsync(other, "other@finnanzze.example");
        (await GetAsync(other)).Color.Should().Be(BrandColor.Indigo);
    }

    [Fact]
    public async Task Preferences_SavedForTheFirstTimeBySimultaneousRequests_NeverFail()
    {
        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(_ => Client.PutAsJsonAsync(
            "/api/preferences", new { theme = "dark", color = "plum", language = "english" }, CancellationToken)));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
        (await WithDbAsync(db => db.UserPreferences.CountAsync(CancellationToken))).Should().Be(1);
        Array.ForEach(responses, response => response.Dispose());
    }

    [Fact]
    public async Task QuickText_ReturnsASuggestion_OrTheReasonItCouldNotRead()
    {
        using var valid = await Client.PostAsJsonAsync("/api/quick-text", new { text = "ifood 48,90" }, CancellationToken);
        using var invalid = await Client.PostAsJsonAsync("/api/quick-text", new { text = "ifood" }, CancellationToken);

        (await valid.ReadAsync<QuickTextResponse>(HttpStatusCode.OK)).Should().Be(new QuickTextResponse(-48.90m, "ifood"));
        await invalid.ShouldFailAsync(HttpStatusCode.BadRequest, "quick_text.no_amount");
    }

    [Fact]
    public async Task FrequentCategories_AreOrderedByUse()
    {
        var account = Account.Create(UserId, "Bank", AccountType.Checking, "BRL", 0m).Value;
        var rare = Category.Create(UserId, "Rare", CategoryKind.Expense, "house", "#5A6B85").Value;
        var common = Category.Create(UserId, "Common", CategoryKind.Expense, "car", "#5A6B85").Value;
        await SaveAsync(account, rare, common, NewTransaction(rare), NewTransaction(common), NewTransaction(common));

        var frequent = await Client.GetFromJsonAsync<Guid[]>("/api/categories/frequent", CancellationToken);

        frequent.Should().Equal(common.Id, rare.Id);

        Transaction NewTransaction(Category category)
        {
            // The day in São Paulo, as the API counts it (D-044); the UTC day is already tomorrow after 21:00
            var today = TimeProvider.System.Today();
            var transaction = Transaction.Create(UserId, account.Id, -1m, today, "Test").Value;
            transaction.Categorize(category.Id);
            return transaction;
        }
    }

    private static async Task<PreferencesDto> GetAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PreferencesDto>("/api/preferences", ApiAssertions.Json, CancellationToken))!;
}
