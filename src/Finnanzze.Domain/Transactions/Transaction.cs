using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Transactions;

public sealed class Transaction : Entity
{
    public const int DescriptionMaxLength = 200;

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

    public static Result<Transaction> Create(
        Guid userId, Guid accountId, decimal amount, DateOnly date, string description)
    {
        description = description.Trim();

        if (amount == 0 || !Money.IsWholeCents(amount))
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidAmount);
        }

        if (description.Length is 0 or > DescriptionMaxLength)
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidDescription);
        }

        return Result.Success(new Transaction
        {
            UserId = userId,
            AccountId = accountId,
            Amount = amount,
            Date = date,
            Description = description,
        });
    }

    public void Categorize(Guid? categoryId) => CategoryId = categoryId;
}
