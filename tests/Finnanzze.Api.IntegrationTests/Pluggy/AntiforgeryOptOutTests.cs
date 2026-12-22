using System.Reflection;
using AwesomeAssertions;
using Finnanzze.Api.Common;
using Finnanzze.Api.Features.Pluggy;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Finnanzze.Api.IntegrationTests.Pluggy;

/// <summary>
/// The antiforgery check skips an endpoint marked with [IgnoreAntiforgeryToken]. Only the Pluggy webhook, which
/// checks a signature instead, may have it; a mark anywhere else would open that endpoint to CSRF.
/// </summary>
public class AntiforgeryOptOutTests
{
    [Fact]
    public void Only_the_Pluggy_webhook_skips_the_antiforgery_check()
    {
        var marked = typeof(ApiController).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(ControllerBase)))
            .SelectMany(type => type.GetMethods().Cast<MemberInfo>().Prepend(type))
            .Where(member => member.GetCustomAttribute<IgnoreAntiforgeryTokenAttribute>() is not null)
            .Select(member => member is Type type ? type.Name : $"{member.DeclaringType!.Name}.{member.Name}");

        marked.Should().Equal(nameof(WebhookController));
    }
}
