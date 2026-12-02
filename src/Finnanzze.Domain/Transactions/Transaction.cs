using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Transactions;

public sealed class Transaction : Entity
{
    public const int DescriptionMaxLength = 200;

    // Keeps a typing mistake, such as the year 0202, from creating centuries of bills
    public static readonly DateOnly MinDate = new(2000, 1, 1);
    public static readonly DateOnly MaxDate = new(2099, 12, 31);

    // Used by EF Core when it loads a transaction from the database
    private Transaction()
    {
    }

    public Guid AccountId { get; private set; }

    public Guid? CategoryId { get; private set; }

    /// <summary>Positive when money comes in, negative when it goes out.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Day in São Paulo, which decides the month the transaction belongs to.</summary>
    public DateOnly Date { get; private set; }

    public string Description { get; private set; } = string.Empty;

    /// <summary>Bill in which the purchase is charged, only for credit cards.</summary>
    public Guid? BillId { get; private set; }

    public Guid? InstallmentPurchaseId { get; private set; }

    public int? InstallmentNumber { get; private set; }

    public static Result<Transaction> Create(
        Guid userId, Guid accountId, decimal amount, DateOnly date, string description)
    {
        var transaction = new Transaction { UserId = userId, AccountId = accountId };

        return transaction.Update(amount, date, description) is { } error
            ? Result.Failure<Transaction>(error)
            : Result.Success(transaction);
    }

    /// <returns>The error that kept the transaction unchanged, or null when it was updated.</returns>
    public DomainError? Update(decimal amount, DateOnly date, string description)
    {
        description = description.Trim();

        if (amount == 0 || !Money.IsWholeCents(amount))
        {
            return TransactionErrors.InvalidAmount;
        }

        if (description.Length is 0 or > DescriptionMaxLength)
        {
            return TransactionErrors.InvalidDescription;
        }

        if (date < MinDate || date > MaxDate)
        {
            return TransactionErrors.InvalidDate;
        }

        // One installment alone cannot change, or the purchase would no longer add up
        if (InstallmentPurchaseId is not null && (amount != Amount || date != Date))
        {
            return TransactionErrors.InInstallments;
        }

        Amount = amount;
        Date = date;
        Description = description;
        return null;
    }

    public void Categorize(Guid? categoryId) => CategoryId = categoryId;

    public void AssignToBill(Guid? billId) => BillId = billId;

    internal void LinkToInstallments(Guid purchaseId, int number)
    {
        InstallmentPurchaseId = purchaseId;
        InstallmentNumber = number;
    }
}
