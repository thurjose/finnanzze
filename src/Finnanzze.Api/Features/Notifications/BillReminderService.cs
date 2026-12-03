using Finnanzze.Api.Data;
using Finnanzze.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>Warns about the bills that close or fall due in the next days, for every user (D-109).</summary>
public sealed class BillReminderService(FinnanzzeDbContext db, Notifier notifier)
{
    public async Task RunAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var until = today.AddDays(BillReminders.DaysBefore);

        // A job has no signed-in user, so it reads every owner and keeps the UserId of each bill
        var transactions = db.Transactions.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter]);
        var transfers = db.Transfers.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter]);
        var cards = db.Accounts.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter]);

        var bills = await (
                from bill in db.Bills.IgnoreQueryFilters([FinnanzzeDbContext.OwnerFilter])
                where (bill.ClosingDate >= today && bill.ClosingDate <= until)
                    || (bill.DueDate >= today && bill.DueDate <= until)
                join card in cards on bill.AccountId equals card.Id
                select new
                {
                    bill.Id,
                    bill.UserId,
                    bill.ClosingDate,
                    bill.DueDate,
                    CardName = card.Name,
                    Total = -transactions.Where(item => item.BillId == bill.Id).Sum(item => item.Amount),
                    Paid = (from transfer in transfers
                            where transfer.PaidBillId == bill.Id
                            join incoming in transactions on transfer.IncomingTransactionId equals incoming.Id
                            select incoming.Amount).Sum(),
                })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        foreach (var bill in bills)
        {
            foreach (var type in BillReminders.For(bill.ClosingDate, bill.DueDate, bill.Total, bill.Paid, today))
            {
                // Before closing, the amount so far; before the due date, what is still missing
                var (amount, date) = type == NotificationType.BillClosing
                    ? (bill.Total, bill.ClosingDate)
                    : (bill.Total - bill.Paid, bill.DueDate);

                await notifier.NotifyAsync(
                    Notification.ForBill(bill.UserId, type, bill.Id, bill.CardName, amount, date), cancellationToken);
            }
        }
    }
}
