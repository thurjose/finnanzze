using Finnanzze.Api.Security;

namespace Finnanzze.Api.IntegrationTests;

/// <summary>Does what the front-end does: reads the antiforgery cookie and sends it in the header.</summary>
public sealed class AntiforgeryHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            using var sessionRequest = new HttpRequestMessage(
                HttpMethod.Get, new Uri(request.RequestUri!, "/api/auth/session"));
            using var session = await base.SendAsync(sessionRequest, cancellationToken);

            var cookie = session.Headers.GetValues("Set-Cookie")
                .Single(value => value.StartsWith(AntiforgeryFilter.CookieName, StringComparison.Ordinal));
            var token = cookie[(AntiforgeryFilter.CookieName.Length + 1)..cookie.IndexOf(';', StringComparison.Ordinal)];
            request.Headers.Add(AntiforgeryFilter.HeaderName, Uri.UnescapeDataString(token));
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
