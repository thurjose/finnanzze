using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.CreditCards;

public sealed class CreditCardService(
    FinnanzzeDbContext db, ICurrentUser currentUser, BillAssigner billAssigner, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<CreditCardResponse>> ListAsync(CancellationToken cancellationToken) =>
        await (from account in db.Accounts
               where account.Type == AccountType.CreditCard
               join card in db.CreditCards on account.Id equals card.AccountId into cards
               from card in cards.DefaultIfEmpty()
               orderby account.Name
               select new CreditCardResponse(
                   account.Id,
                   account.Name,
                   account.CurrencyCode,
                   card == null ? null : card.Limit,
                   card == null ? null : card.ClosingDay,
                   card == null ? null : card.DueDay,
                   Math.Max(0, -(account.OpeningBalance + db.Transactions
                       .Where(transaction => transaction.AccountId == account.Id)
                       .Sum(transaction => transaction.Amount)))))
            .ToListAsync(cancellationToken);

    /// <summary>Creates or changes the card settings. New days only move the bills that did not close yet.</summary>
    public async Task<DomainError?> SaveAsync(
        Guid accountId, SaveCreditCardRequest request, CancellationToken cancellationToken)
    {
        if (await db.Accounts.SingleOrDefaultAsync(item => item.Id == accountId, cancellationToken) is not { } account)
        {
            return AccountErrors.NotFound;
        }

        if (account.Type != AccountType.CreditCard)
        {
            return CreditCardErrors.NotACreditCard;
        }

        if (await billAssigner.FindCardAsync(accountId, cancellationToken) is { } card)
        {
            if (card.Update(request.Limit, request.ClosingDay, request.DueDay) is { } error)
            {
                return error;
            }

            card.RescheduleOpenBills(await billAssigner.LoadBillsAsync(accountId, cancellationToken), timeProvider.Today());
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }

        var created = CreditCard.Create(
            currentUser.Id, accountId, request.Limit, request.ClosingDay, request.DueDay);

        if (!created.IsSuccess)
        {
            return created.Error;
        }

        await using var databaseTransaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Add(created.Value);
        await db.SaveChangesAsync(cancellationToken);

        // The purchases made before the settings existed go to their bills now
        var purchases = await db.Transactions
            .Where(transaction => transaction.AccountId == accountId)
            .Where(transaction => !db.Transfers.Any(transfer => transfer.IncomingTransactionId == transaction.Id))
            .ToListAsync(cancellationToken);
        await billAssigner.AssignByDateAsync(accountId, purchases, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await databaseTransaction.CommitAsync(cancellationToken);
        return null;
    }

    public async Task<Result<IReadOnlyList<BillResponse>>> ListBillsAsync(
        Guid accountId, CancellationToken cancellationToken)
    {
        if (await billAssigner.FindCardAsync(accountId, cancellationToken) is null)
        {
            return Result.Failure<IReadOnlyList<BillResponse>>(CreditCardErrors.NotFound);
        }

        var bills = await db.Bills
            .Where(bill => bill.AccountId == accountId)
            .OrderBy(bill => bill.ClosingDate)
            .Select(bill => new
            {
                Bill = bill,
                Total = -db.Transactions.Where(item => item.BillId == bill.Id).Sum(item => item.Amount),
                Paid = (from transfer in db.Transfers
                        where transfer.PaidBillId == bill.Id
                        join incoming in db.Transactions on transfer.IncomingTransactionId equals incoming.Id
                        select incoming.Amount).Sum(),
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var today = timeProvider.Today();
        var openId = bills.FirstOrDefault(item => !item.Bill.IsClosed(today))?.Bill.Id;

        return Result.Success<IReadOnlyList<BillResponse>>([.. bills.Select(item => new BillResponse(
            item.Bill.Id,
            accountId,
            item.Bill.ClosingDate,
            item.Bill.DueDate,
            GetStatus(item.Bill, item.Total, item.Paid),
            item.Total,
            item.Paid))]);

        BillStatus GetStatus(Bill bill, decimal total, decimal paid) => bill.IsClosed(today)
            ? paid >= total ? BillStatus.Paid : BillStatus.Closed
            : bill.Id == openId ? BillStatus.Open : BillStatus.Future;
    }

    /// <summary>Registers the payment as a transfer to the card, so it never counts as an expense (D-008).</summary>
    public async Task<DomainError?> PayBillAsync(Guid billId, PayBillRequest request, CancellationToken cancellationToken)
    {
        if (await db.Bills.SingleOrDefaultAsync(item => item.Id == billId, cancellationToken) is not { } bill)
        {
            return CreditCardErrors.BillNotFound;
        }

        var isValidAccount = await db.Accounts.AnyAsync(
            account => account.Id == request.FromAccountId && account.Type != AccountType.CreditCard, cancellationToken);

        if (!isValidAccount)
        {
            return TransactionErrors.UnknownAccount;
        }

        var outgoing = Transaction.Create(
            currentUser.Id, request.FromAccountId, -request.Amount, request.Date, request.Description);
        var incoming = Transaction.Create(
            currentUser.Id, bill.AccountId, request.Amount, request.Date, request.Description);

        if (!outgoing.IsSuccess || !incoming.IsSuccess)
        {
            return outgoing.IsSuccess ? incoming.Error : outgoing.Error;
        }

        var transfer = Transfer.Create(outgoing.Value, incoming.Value, bill.Id);

        if (!transfer.IsSuccess)
        {
            return transfer.Error;
        }

        db.AddRange(outgoing.Value, incoming.Value, transfer.Value);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }
}
