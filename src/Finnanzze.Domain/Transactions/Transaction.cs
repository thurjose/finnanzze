using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Transactions;

public sealed class Transaction : Entity
{
    public const int DescriptionMaxLength = 200;
    public const int ExternalIdMaxLength = 64;
    public const int DocumentMaxLength = 14;
    public const int ExternalCategoryIdMaxLength = 16;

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

    /// <summary>The id at Pluggy, which stays the same between syncs (D-061). Null for manual transactions.</summary>
    public string? ExternalId { get; private set; }

    /// <summary>Not yet settled at the bank, such as a card purchase outside a closed bill. It can still change.</summary>
    public bool IsPending { get; private set; }

    /// <summary>CPF or CNPJ of the other party, only digits (D-113). Never written to the logs (D-090).</summary>
    public string? CounterpartDocument { get; private set; }

    /// <summary>Payer and receiver have the same document, the strongest sign of a transfer between own accounts.</summary>
    public bool SamePerson { get; private set; }

    /// <summary>Pluggy's category id, kept so the category mapping can be applied again later (D-064).</summary>
    public string? ExternalCategoryId { get; private set; }

    /// <summary>
    /// When the user said a manual transaction of a synced account has no pair at Pluggy, so the review stops
    /// asking about it (D-068).
    /// </summary>
    public DateTimeOffset? KeptWithoutMatchAt { get; private set; }

    /// <summary>
    /// When this imported transaction took the place of a manual one, keeping its category (D-068). A merged
    /// transaction is no longer a candidate for the other manual ones.
    /// </summary>
    public DateTimeOffset? MergedAt { get; private set; }

    public static Result<Transaction> Create(
        Guid userId, Guid accountId, decimal amount, DateOnly date, string description)
    {
        var transaction = new Transaction { UserId = userId, AccountId = accountId };

        return transaction.Update(amount, date, description) is { } error
            ? Result.Failure<Transaction>(error)
            : Result.Success(transaction);
    }

    /// <summary>A transaction read from Pluggy, already converted by the import rules.</summary>
    public static Result<Transaction> CreateImported(Guid userId, Guid accountId, ImportedData data)
    {
        var created = Create(userId, accountId, data.Amount, data.Date, data.Description);
        if (!created.IsSuccess)
        {
            return created;
        }

        var transaction = created.Value;
        transaction.ExternalId = data.ExternalId;
        transaction.IsPending = data.IsPending;
        transaction.CounterpartDocument = data.CounterpartDocument;
        transaction.SamePerson = data.SamePerson;
        transaction.ExternalCategoryId = data.ExternalCategoryId;
        return Result.Success(transaction);
    }

    /// <summary>
    /// Applies a newer read of the same transaction. Only a pending one changes, since the bank may still adjust
    /// it; a settled one keeps what the user may have edited.
    /// </summary>
    /// <returns>True when something changed.</returns>
    public bool RefreshImported(ImportedData data)
    {
        if (!IsPending || InstallmentPurchaseId is not null || Update(data.Amount, data.Date, data.Description) is not null)
        {
            return false;
        }

        IsPending = data.IsPending;
        return true;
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

    /// <summary>Takes the id the same transaction has in a renewed item (D-061), so it is not imported again.</summary>
    public void ReplaceExternalId(string externalId) => ExternalId = externalId;

    /// <summary>
    /// Stops the review from asking about a manual transaction that will never come from Pluggy (D-068). Asking
    /// again keeps the first date.
    /// </summary>
    /// <returns>The error that kept the transaction unchanged, or null when it is kept.</returns>
    public DomainError? KeepWithoutMatch(DateTimeOffset now)
    {
        if (ExternalId is not null || InstallmentPurchaseId is not null)
        {
            return Sync.ReviewErrors.NotManual;
        }

        KeptWithoutMatchAt ??= now;
        return null;
    }

    /// <summary>Takes the category of the manual transaction it replaces, when it has one (D-068).</summary>
    internal void MarkMerged(Guid? manualCategoryId, DateTimeOffset now)
    {
        CategoryId = manualCategoryId ?? CategoryId;
        MergedAt = now;
    }

    internal void LinkToInstallments(Guid purchaseId, int number)
    {
        InstallmentPurchaseId = purchaseId;
        InstallmentNumber = number;
    }
}

/// <summary>What the import keeps of a Pluggy transaction, with the sign and the day of the app.</summary>
public sealed record ImportedData(
    string ExternalId,
    decimal Amount,
    DateOnly Date,
    string Description,
    bool IsPending,
    string? CounterpartDocument,
    bool SamePerson,
    string? ExternalCategoryId);
