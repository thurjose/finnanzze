using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Api.IntegrationTests.Features;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Pluggy;

public sealed class PluggySettingsApiTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Url = "/api/pluggy/settings";

    [Fact]
    public async Task The_secret_date_is_unknown_until_the_user_tells_it()
    {
        using var response = await Client.GetAsync(Url, CancellationToken);

        (await response.ReadAsync<PluggySettingsResponse>(HttpStatusCode.OK)).ClientSecretExpiresOn.Should().BeNull();
    }

    [Fact]
    public async Task Saving_creates_the_row_once_and_then_changes_it()
    {
        (await PutAsync("2027-06-19")).ClientSecretExpiresOn.Should().Be(new DateOnly(2027, 6, 19));
        (await PutAsync("2027-12-16")).ClientSecretExpiresOn.Should().Be(new DateOnly(2027, 12, 16));

        using var response = await Client.GetAsync(Url, CancellationToken);
        (await response.ReadAsync<PluggySettingsResponse>(HttpStatusCode.OK)).ClientSecretExpiresOn
            .Should().Be(new DateOnly(2027, 12, 16));
        (await WithDbAsync(db => db.PluggySettings.CountAsync(CancellationToken))).Should().Be(1);
    }

    [Fact]
    public async Task A_date_in_the_past_is_accepted_and_null_forgets_the_date()
    {
        (await PutAsync("2026-01-01")).ClientSecretExpiresOn.Should().Be(new DateOnly(2026, 1, 1));
        (await PutAsync(null)).ClientSecretExpiresOn.Should().BeNull();
    }

    [Fact]
    public async Task Each_user_sees_and_changes_only_their_own_date()
    {
        await PutAsync("2027-06-19");
        var otherEmail = "other@finnanzze.example";
        var otherId = await CreateOtherUserAsync(otherEmail);
        using var other = Factory.CreateBrowser();
        await SignInAsync(other, otherEmail);

        using var read = await other.GetAsync(Url, CancellationToken);
        (await read.ReadAsync<PluggySettingsResponse>(HttpStatusCode.OK)).ClientSecretExpiresOn.Should().BeNull();
        using var change = await other.PutAsJsonAsync(Url, new { clientSecretExpiresOn = "2028-01-01" }, CancellationToken);
        change.StatusCode.Should().Be(HttpStatusCode.OK);

        var rows = await WithDbAsync(db => db.PluggySettings.IgnoreQueryFilters()
            .Select(settings => new { settings.UserId, settings.ClientSecretExpiresOn }).ToListAsync(CancellationToken));
        rows.Should().BeEquivalentTo(
        [
            new { UserId, ClientSecretExpiresOn = (DateOnly?)new DateOnly(2027, 6, 19) },
            new { UserId = otherId, ClientSecretExpiresOn = (DateOnly?)new DateOnly(2028, 1, 1) },
        ]);
    }

    [Fact]
    public async Task The_settings_need_a_session()
    {
        using var anonymous = Factory.CreateBrowser();

        using var response = await anonymous.GetAsync(Url, CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<PluggySettingsResponse> PutAsync(string? date)
    {
        using var response = await Client.PutAsJsonAsync(Url, new { clientSecretExpiresOn = date }, CancellationToken);
        return await response.ReadAsync<PluggySettingsResponse>(HttpStatusCode.OK);
    }
}
