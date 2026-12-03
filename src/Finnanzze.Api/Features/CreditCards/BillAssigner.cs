using Finnanzze.Api.Data;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.CreditCards;

/// <summary>Puts card transactions in their bills, creating the bills that are missing. The caller saves.</summary>
public sealed class BillAssigner(FinnanzzeDbContext db)
{
    public async Task AssignByDateAsync(
        Guid accountId, IReadOnlyCollection<Transaction> transactions, CancellationToken cancellationToken)
    {
        if (await FindCardAsync(accountId, cancellationToken) is not { } card)
        {
            return;
        }

        var bills = await LoadBillsAsync(accountId, cancellationToken);

        foreach (var transaction in transactions)
        {
            transaction.AssignToBill(card.FindOrAddBill(bills, transaction.Date).Id);
        }

        AddNew(bills);
    }

    public async Task AssignInstallmentsAsync(
        CreditCard card, IReadOnlyList<Transaction> installments, CancellationToken cancellationToken)
    {
        var bills = await LoadBillsAsync(card.AccountId, cancellationToken);
        card.AssignInstallments(bills, installments);
        AddNew(bills);
    }

    public Task<CreditCard?> FindCardAsync(Guid accountId, CancellationToken cancellationToken) =>
        db.CreditCards.SingleOrDefaultAsync(card => card.AccountId == accountId, cancellationToken);

    public Task<List<Bill>> LoadBillsAsync(Guid accountId, CancellationToken cancellationToken) =>
        db.Bills.Where(bill => bill.AccountId == accountId).ToListAsync(cancellationToken);

    private void AddNew(IEnumerable<Bill> bills) =>
        db.AddRange(bills.Where(bill => db.Entry(bill).State == EntityState.Detached));
}
