using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Installments;

public static class InstallmentSplitter
{
    private const int CentsDecimals = 2;
    private const decimal OneCent = 0.01m;

    /// <summary>
    /// Splits a total into installments that always add up to it.
    /// Each installment is truncated to cents, and the cents left over go to the first one.
    /// </summary>
    public static Result<IReadOnlyList<decimal>> Split(decimal total, int count)
    {
        if (count < 1)
        {
            return Result.Failure<IReadOnlyList<decimal>>(InstallmentErrors.InvalidCount);
        }

        if (total <= 0 || total != TruncateToCents(total))
        {
            return Result.Failure<IReadOnlyList<decimal>>(InstallmentErrors.InvalidTotal);
        }

        var amount = TruncateToCents(total / count);

        if (amount < OneCent)
        {
            return Result.Failure<IReadOnlyList<decimal>>(InstallmentErrors.TotalTooSmall);
        }

        var installments = new decimal[count];
        Array.Fill(installments, amount);
        installments[0] = total - (amount * (count - 1));

        return Result.Success<IReadOnlyList<decimal>>(installments);
    }

    private static decimal TruncateToCents(decimal value) =>
        decimal.Round(value, CentsDecimals, MidpointRounding.ToZero);
}
