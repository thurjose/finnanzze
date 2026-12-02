using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;

namespace Finnanzze.Domain.Installments;

/// <summary>A purchase in installments. Each installment is a transaction in its own month (D-009).</summary>
public sealed class InstallmentPurchase : Entity
{
    public const int MinCount = 2;
    public const int MaxCount = 72;

    // Used by EF Core when it loads a purchase from the database
    private InstallmentPurchase()
    {
    }

    public Guid AccountId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public decimal Total { get; private set; }

    public int Count { get; private set; }

    /// <param name="userId">Owner of the purchase.</param>
    /// <param name="accountId">The credit card account.</param>
    /// <param name="categoryId">Category of every installment.</param>
    /// <param name="total">Positive amount of the whole purchase.</param>
    /// <param name="count">Number of installments.</param>
    /// <param name="date">Day of the purchase, which is also the day of the first installment.</param>
    /// <param name="description">What was bought.</param>
    public static Result<InstallmentPlan> Create(
        Guid userId, Guid accountId, Guid? categoryId, decimal total, int count, DateOnly date, string description)
    {
        if (count is < MinCount or > MaxCount)
        {
            return Result.Failure<InstallmentPlan>(InstallmentErrors.InvalidCount);
        }

        var amounts = InstallmentSplitter.Split(total, count);

        if (!amounts.IsSuccess)
        {
            return Result.Failure<InstallmentPlan>(amounts.Error);
        }

        var purchase = new InstallmentPurchase
        {
            UserId = userId,
            AccountId = accountId,
            Description = description.Trim(),
            Total = total,
            Count = count,
        };
        var installments = new List<Transaction>(count);

        foreach (var (index, amount) in amounts.Value.Index())
        {
            var installment = Transaction.Create(userId, accountId, -amount, date.AddMonths(index), description);

            if (!installment.IsSuccess)
            {
                return Result.Failure<InstallmentPlan>(installment.Error);
            }

            installment.Value.Categorize(categoryId);
            installment.Value.LinkToInstallments(purchase.Id, index + 1);
            installments.Add(installment.Value);
        }

        return Result.Success(new InstallmentPlan(purchase, installments));
    }

    /// <summary>After deleting the future installments, what is left becomes the whole purchase.</summary>
    public void KeepOnly(IReadOnlyCollection<Transaction> installments)
    {
        Count = installments.Count;
        Total = -installments.Sum(installment => installment.Amount);
    }
}

public sealed record InstallmentPlan(InstallmentPurchase Purchase, IReadOnlyList<Transaction> Installments);
