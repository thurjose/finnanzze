using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;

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

    /// <summary>
    /// Finds the bill of a purchase. When it is missing, adds it and every month up to the existing ones,
    /// so the first bill that closes after the purchase is always the right one.
    /// </summary>
    /// <param name="bills">All the bills of the card. The new ones are added to it.</param>
    /// <param name="purchaseDate">Day of the purchase.</param>
    public Bill FindOrAddBill(ICollection<Bill> bills, DateOnly purchaseDate)
    {
        if (bills.Count == 0)
        {
            bills.Add(NewBill(BillCycle.ClosingDateFor(purchaseDate, ClosingDay)));
        }

        while (bills.Max(bill => bill.ClosingDate) is var last && last <= purchaseDate)
        {
            bills.Add(NewBill(BillCycle.ClosingDateAfter(last, 1, ClosingDay)));
        }

        while (BillCycle.ClosingDateAfter(bills.Min(bill => bill.ClosingDate), -1, ClosingDay) is var previous
            && previous > purchaseDate)
        {
            bills.Add(NewBill(previous));
        }

        return bills.Where(bill => bill.ClosingDate > purchaseDate).MinBy(bill => bill.ClosingDate)!;
    }

    /// <summary>
    /// Puts each installment in the bill after the previous one's. Going by the dates alone, a short month
    /// could put two installments in the same bill and leave the next one empty.
    /// </summary>
    /// <param name="bills">All the bills of the card. The new ones are added to it.</param>
    /// <param name="installments">The installments of one purchase, in order.</param>
    public void AssignInstallments(ICollection<Bill> bills, IReadOnlyList<Transaction> installments)
    {
        var bill = FindOrAddBill(bills, installments[0].Date);

        foreach (var installment in installments)
        {
            installment.AssignToBill(bill.Id);

            // A purchase on the closing day belongs to the next bill, so this is the one that follows
            bill = FindOrAddBill(bills, bill.ClosingDate);
        }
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
