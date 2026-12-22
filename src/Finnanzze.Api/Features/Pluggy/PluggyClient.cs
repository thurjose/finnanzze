using Microsoft.Extensions.Options;

namespace Finnanzze.Api.Features.Pluggy;

/// <summary>A failed call to Pluggy. It carries only the status and Pluggy's error code, never account data.</summary>
public sealed class PluggyException(string endpoint, int status, string? code)
    : Exception($"Pluggy answered {status} ({code ?? "no code"}) to {endpoint}")
{
    public int Status { get; } = status;

    /// <summary>Such as CLIENT_KEYS_UNAUTHORIZED or ITEM_NOT_FOUND.</summary>
    public string? Code { get; } = code;
}

/// <summary>
/// The few Pluggy endpoints the sync needs (D-061), over a typed HttpClient. Each method is one call, so it is
/// easy to follow and to test with a fake handler (D-077).
/// </summary>
public sealed class PluggyClient(HttpClient http, PluggyApiKeyStore keys, IOptions<PluggyOptions> options)
{
    public bool IsConfigured => options.Value.IsConfigured;

    public async Task<PluggyItem> GetItemAsync(string itemId, CancellationToken cancellationToken) =>
        await GetAsync<PluggyItem>("/items/{id}", $"/items/{Uri.EscapeDataString(itemId)}", cancellationToken);

    /// <summary>All accounts of an item. Pages hold up to 500, so one page is the usual case.</summary>
    public async Task<IReadOnlyList<PluggyAccount>> GetAccountsAsync(string itemId, CancellationToken cancellationToken)
    {
        var accounts = new List<PluggyAccount>();
        for (var page = 1; ; page++)
        {
            var body = await GetAsync<PluggyPage<PluggyAccount>>(
                "/accounts", $"/accounts?itemId={Uri.EscapeDataString(itemId)}&pageSize=500&page={page}", cancellationToken);
            accounts.AddRange(body.Results);

            if (page >= body.TotalPages)
            {
                return accounts;
            }
        }
    }

    /// <summary>
    /// Pluggy's whole category tree (D-064). It comes in numbered pages of up to 500, like the accounts; each
    /// category points to its parent through parentId.
    /// </summary>
    public async Task<IReadOnlyList<PluggyCategory>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = new List<PluggyCategory>();
        for (var page = 1; ; page++)
        {
            var body = await GetAsync<PluggyPage<PluggyCategory>>("/categories", $"/categories?pageSize=500&page={page}", cancellationToken);
            categories.AddRange(body.Results);

            if (page >= body.TotalPages)
            {
                return categories;
            }
        }
    }

    /// <summary>
    /// Transactions of an account from a day on, through the cursor endpoint (the old GET /transactions ends on
    /// 2026-12-31). Each page brings in "next" the query of the following one, ready to use.
    /// </summary>
    public async Task<IReadOnlyList<PluggyTransaction>> GetTransactionsAsync(
        string accountId, DateOnly from, CancellationToken cancellationToken)
    {
        var transactions = new List<PluggyTransaction>();
        string? next = $"?accountId={Uri.EscapeDataString(accountId)}&dateFrom={from:yyyy-MM-dd}";

        while (next is not null)
        {
            var body = await GetAsync<PluggyCursorPage<PluggyTransaction>>("/v2/transactions", $"/v2/transactions{next}", cancellationToken);
            transactions.AddRange(body.Results);
            next = body.Next;
        }

        return transactions;
    }

    // endpoint is the route without ids, such as /items/{id}, which is all an error carries (D-090);
    // pathAndQuery is the real address, with the ids
    private async Task<T> GetAsync<T>(string endpoint, string pathAndQuery, CancellationToken cancellationToken)
    {
        var apiKey = await keys.GetAsync(() => AuthenticateAsync(cancellationToken), cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(pathAndQuery, UriKind.Relative));
        request.Headers.Add("X-API-KEY", apiKey);
        using var response = await http.SendAsync(request, cancellationToken);

        // An expired key is thrown away, so the next sync asks for a new one
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            keys.Forget();
        }

        return await ReadAsync<T>(response, endpoint, cancellationToken);
    }

    /// <summary>Trades the client id and secret for an API key, which lasts 2 hours.</summary>
    private async Task<string> AuthenticateAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.IsConfigured)
        {
            throw new InvalidOperationException("Pluggy:ClientId and Pluggy:ClientSecret are not set.");
        }

        using var response = await http.PostAsJsonAsync(
            "/auth", new { clientId = settings.ClientId, clientSecret = settings.ClientSecret }, cancellationToken);
        var body = await ReadAsync<PluggyAuthResponse>(response, "/auth", cancellationToken);
        return body.ApiKey;
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, string endpoint, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            var error = await ReadErrorAsync(response, cancellationToken);
            throw new PluggyException(endpoint, (int)response.StatusCode, error?.CodeDescription);
        }

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new PluggyException(endpoint, (int)response.StatusCode, "EMPTY_BODY");
    }

    private static async Task<PluggyErrorBody?> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<PluggyErrorBody>(cancellationToken);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private sealed record PluggyErrorBody(string? CodeDescription, string? Message);
}

/// <summary>
/// Keeps the API key between calls, since the typed client is created again for each use. The key is renewed
/// 10 minutes before its 2 hours end, and only one caller asks Pluggy for it at a time.
/// </summary>
public sealed class PluggyApiKeyStore(TimeProvider time) : IDisposable
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(2) - TimeSpan.FromMinutes(10);

    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _key;
    private DateTimeOffset _expiresAt;

    public async Task<string> GetAsync(Func<Task<string>> authenticate, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_key is null || time.GetUtcNow() >= _expiresAt)
            {
                _key = await authenticate();
                _expiresAt = time.GetUtcNow() + Lifetime;
            }

            return _key;
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Forget() => _key = null;

    public void Dispose() => _lock.Dispose();
}
