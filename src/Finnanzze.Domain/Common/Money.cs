namespace Finnanzze.Domain.Common;

public static class Money
{
    private const int CentsDecimals = 2;

    public static decimal TruncateToCents(decimal value) =>
        decimal.Round(value, CentsDecimals, MidpointRounding.ToZero);

    public static bool IsWholeCents(decimal value) => value == TruncateToCents(value);
}
