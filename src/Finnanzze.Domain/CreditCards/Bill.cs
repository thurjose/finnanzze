using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.CreditCards;

/// <summary>One bill of a card. It has its own dates, because banks move them from month to month.</summary>
public sealed class Bill : Entity
{
    internal Bill(Guid userId, Guid accountId, DateOnly closingDate, DateOnly dueDate)
    {
        UserId = userId;
        AccountId = accountId;
        ClosingDate = closingDate;
        DueDate = dueDate;
    }

    // Used by EF Core when it loads a bill from the database
    private Bill()
    {
    }

    public Guid AccountId { get; private set; }

    public DateOnly ClosingDate { get; private set; }

    public DateOnly DueDate { get; private set; }

    public bool IsClosed(DateOnly today) => ClosingDate <= today;

    internal void Reschedule(DateOnly closingDate, DateOnly dueDate)
    {
        ClosingDate = closingDate;
        DueDate = dueDate;
    }
}
