using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Installments;

public sealed class InstallmentService(
    FinnanzzeDbContext db, ICurrentUser currentUser, BillAssigner billAssigner, TimeProvider timeProvider)
{
    /// <summary>The purchases that still have something to be charged.</summary>
    public async Task<IReadOnlyList<InstallmentPurchaseResponse>> ListOngoingAsync(CancellationToken cancellationToken)
    {
        var today = timeProvider.Today();

        var purchases = await (
            from purchase in db.InstallmentPurchases
            join installment in db.Transactions on purchase.Id equals installment.InstallmentPurchaseId
            join bill in db.Bills on installment.BillId equals bill.Id
            select new { purchase, installment.Amount, IsCharged = bill.ClosingDate <= today })
            .ToListAsync(cancellationToken);

        return
        [
            .. purchases
                .GroupBy(item => item.purchase)
                .Select(group => new InstallmentPurchaseResponse(
                    group.Key.Id,
                    group.Key.AccountId,
                    group.Key.Description,
                    group.Key.Total,
                    group.Key.Count,
                    group.Count(item => item.IsCharged),
                    -group.Where(item => !item.IsCharged).Sum(item => item.Amount)))
                .Where(purchase => purchase.Remaining > 0)
                .OrderByDescending(purchase => purchase.Remaining),
        ];
    }

    public async Task<DomainError?> CreateAsync(
        CreateInstallmentPurchaseRequest request, CancellationToken cancellationToken)
    {
        if (await billAssigner.FindCardAsync(request.AccountId, cancellationToken) is not { } card)
        {
            return CreditCardErrors.NotFound;
        }

        if (request.CategoryId is { } categoryId
            && !await db.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
        {
            return TransactionErrors.UnknownCategory;
        }

        var plan = InstallmentPurchase.Create(
            currentUser.Id,
            request.AccountId,
            request.CategoryId,
            request.Total,
            request.Count,
            request.Date,
            request.Description);

        if (!plan.IsSuccess)
        {
            return plan.Error;
        }

        await billAssigner.AssignInstallmentsAsync(card, plan.Value.Installments, cancellationToken);
        db.Add(plan.Value.Purchase);
        db.AddRange(plan.Value.Installments);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<DomainError?> DeleteAsync(Guid id, DeleteScope scope, CancellationToken cancellationToken)
    {
        if (await db.InstallmentPurchases.SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is not { } purchase)
        {
            return InstallmentErrors.NotFound;
        }

        var today = timeProvider.Today();
        var installments = await (
            from installment in db.Transactions
            where installment.InstallmentPurchaseId == id
            join bill in db.Bills on installment.BillId equals bill.Id
            select new { installment, IsCharged = bill.ClosingDate <= today })
            .ToListAsync(cancellationToken);

        var kept = installments
            .Where(item => scope == DeleteScope.Future && item.IsCharged)
            .Select(item => item.installment)
            .ToList();

        db.RemoveRange(installments.Select(item => item.installment).Except(kept));

        if (kept.Count == 0)
        {
            db.Remove(purchase);
        }
        else
        {
            purchase.KeepOnly(kept);
        }

        await db.SaveChangesAsync(cancellationToken);
        return null;
    }
}
