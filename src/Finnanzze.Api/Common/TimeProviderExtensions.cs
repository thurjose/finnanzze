namespace Finnanzze.Api.Common;

public static class TimeProviderExtensions
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>Today in São Paulo, whatever the time zone of the server (D-044).</summary>
    public static DateOnly Today(this TimeProvider timeProvider) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SaoPaulo).DateTime);
}
