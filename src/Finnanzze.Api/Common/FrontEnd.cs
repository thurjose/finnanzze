namespace Finnanzze.Api.Common;

/// <summary>Serves the built front-end from the web root, so the whole app lives at one address (D-016).</summary>
public static class FrontEnd
{
    private const string NeverChanges = "public, max-age=31536000, immutable";
    private const string AlwaysCheck = "no-cache";

    // Vite puts a hash of the content in these names. The other files keep their names between versions.
    private static readonly StaticFileOptions Files = new()
    {
        OnPrepareResponse = context => context.Context.Response.Headers.CacheControl =
            context.Context.Request.Path.StartsWithSegments("/assets") ? NeverChanges : AlwaysCheck,
    };

    public static void UseFrontEndFiles(this WebApplication app) => app.UseStaticFiles(Files);

    /// <summary>Any other address opens the app, whose router shows the page. An unknown API address stays a 404.</summary>
    public static void MapFrontEndPages(this WebApplication app)
    {
        app.MapFallback("/api/{**path}", () => Results.NotFound());
        app.MapFallbackToFile("index.html", Files);
    }
}
