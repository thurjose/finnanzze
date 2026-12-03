namespace Finnanzze.Api.Features.Auth;

/// <summary>
/// "Safari · iPhone" from the User-Agent header. Only the browser and the system, in names that need no
/// translation, so the notice says enough without keeping the whole header (D-090).
/// </summary>
public static class DeviceDescription
{
    // The order matters: Edge and Opera also say Chrome, and Chrome also says Safari
    private static readonly (string Marker, string Name)[] Browsers =
    [
        ("Edg", "Edge"),
        ("OPR/", "Opera"),
        ("Firefox/", "Firefox"),
        ("FxiOS/", "Firefox"),
        ("CriOS/", "Chrome"),
        ("Chrome/", "Chrome"),
        ("Safari/", "Safari"),
    ];

    // iPhone and iPad before Mac, and Android before Linux, for the same reason
    private static readonly (string Marker, string Name)[] Systems =
    [
        ("iPhone", "iPhone"),
        ("iPad", "iPad"),
        ("Android", "Android"),
        ("CrOS", "ChromeOS"),
        ("Macintosh", "Mac"),
        ("Windows", "Windows"),
        ("Linux", "Linux"),
    ];

    public static string From(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return "";
        }

        var parts = new[] { Find(Browsers, userAgent), Find(Systems, userAgent) }.OfType<string>();
        return string.Join(" · ", parts);
    }

    private static string? Find((string Marker, string Name)[] candidates, string userAgent) =>
        candidates.FirstOrDefault(candidate => userAgent.Contains(candidate.Marker, StringComparison.Ordinal)).Name;
}
