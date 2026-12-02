using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.CreditCards;

/// <summary>What an account of the credit card type has besides the account itself.</summary>
public sealed class CreditCard : Entity
{
    private const int LastDay = 31;

    // Used by EF Core when it loads a card from the database
    private CreditCard()
    {
    }

    public Guid AccountId { get; private set; }

    public decimal Limit { get; private set; }

    public int ClosingDay { get; private set; }

    public int DueDay { get; private set; }

    public static Result<CreditCard> Create(Guid userId, Guid accountId, decimal limit, int closingDay, int dueDay)
    {
        var card = new CreditCard { UserId = userId, AccountId = accountId };

        return card.Update(limit, closingDay, dueDay) is { } error
            ? Result.Failure<CreditCard>(error)
            : Result.Success(card);
    }

    /// <returns>The error that kept the card unchanged, or null when it was updated.</returns>
    public DomainError? Update(decimal limit, int closingDay, int dueDay)
    {
        if (limit <= 0 || !Money.IsWholeCents(limit))
        {
            return CreditCardErrors.InvalidLimit;
        }

        if (closingDay is < 1 or > LastDay)
        {
            return CreditCardErrors.InvalidClosingDay;
        }

        if (dueDay is < 1 or > LastDay || dueDay == closingDay)
        {
            return CreditCardErrors.InvalidDueDay;
        }

        Limit = limit;
        ClosingDay = closingDay;
        DueDay = dueDay;
        return null;
    }

    public Bill NewBill(DateOnly closingDate) =>
        new(UserId, AccountId, closingDate, BillCycle.DueDateFor(closingDate, DueDay));

    /// <summary>Applies new days to the bills that did not close yet. The purchases stay in their bills.</summary>
    public void RescheduleOpenBills(IEnumerable<Bill> bills, DateOnly today)
    {
        var first = BillCycle.ClosingDateFor(today, ClosingDay);

        foreach (var (index, bill) in bills.Where(bill => !bill.IsClosed(today)).OrderBy(bill => bill.ClosingDate).Index())
        {
            var closingDate = BillCycle.ClosingDateAfter(first, index, ClosingDay);
            bill.Reschedule(closingDate, BillCycle.DueDateFor(closingDate, DueDay));
        }
    }
}
