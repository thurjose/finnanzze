using Finnanzze.Api.Data;
using Finnanzze.Api.Data.Configurations;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Api.Features.Review;
using Finnanzze.Api.Features.Rules;
using Finnanzze.Api.Users;
using Finnanzze.Domain.BillImport;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.BillImport;

/// <summary>
/// Imports the PDF of a card bill in two steps (D-116): the preview reads it and says what each line would become;
/// the confirmation takes the lines back, matches them again against what the card has now and saves.
/// </summary>
public sealed class BillImportService(
    FinnanzzeDbContext db,
    ICurrentUser currentUser,
    BillAssigner bills,
    TransactionMerger merger,
    TransactionCategorizer categorizer)
{
    public async Task<Result<BillPreviewResponse>> PreviewAsync(
        Guid accountId, byte[] pdf, string? password, CancellationToken cancellationToken)
    {
        if (!await IsCardAsync(accountId, cancellationToken))
        {
            return Result.Failure<BillPreviewResponse>(CreditCardErrors.NotFound);
        }

        var words = BillPdfReader.Read(pdf, password);
        if (!words.IsSuccess)
        {
            return Result.Failure<BillPreviewResponse>(words.Error);
        }

        var bill = BradescoBillReader.Read(words.Value);
        if (!bill.IsSuccess)
        {
            return Result.Failure<BillPreviewResponse>(bill.Error);
        }

        var lines = bill.Value.Lines;
        var matches = await ClassifyAsync(accountId, lines, cancellationToken);
        return Result.Success(new BillPreviewResponse(
            bill.Value.DueDate,
            bill.Value.Total,
            [.. lines.Select((line, index) => new BillPreviewLine(
                new BillImportLine(line.Date, line.Description, line.Amount, line.InstallmentNumber, line.InstallmentCount),
                line.IsForeign,
                matches[index].Status,
                matches[index].Transaction?.Id))]));
    }

    public async Task<Result<BillImportResultResponse>> ConfirmAsync(
        Guid accountId, ConfirmBillImportRequest request, CancellationToken cancellationToken)
    {
        if (!await IsCardAsync(accountId, cancellationToken))
        {
            return Result.Failure<BillImportResultResponse>(CreditCardErrors.NotFound);
        }

        // The lines come back from the front; their ids are computed here again, never taken from the request
        List<BillLine> lines = [.. request.Lines.Select(line => new BillLine(
            line.Date, line.Description.Trim(), line.Amount, line.InstallmentNumber, line.InstallmentCount, IsForeign: false))];
        var keys = BillLineKeys.For(lines);
        var matches = await ClassifyAsync(accountId, lines, cancellationToken);

        var created = new List<Transaction>();
        var (merged, confirmed, skipped) = (0, 0, 0);
        var pairs = new List<(Transaction Manual, Transaction Imported)>();
        for (var index = 0; index < lines.Count; index++)
        {
            var (status, matched) = matches[index];
            switch (status)
            {
                case BillLineStatus.Imported:
                    skipped++;
                    continue;

                case BillLineStatus.Installment:
                    // The installment keeps everything; it only takes the id, so the next import leaves it out
                    matched!.ReplaceExternalId(keys[index]);
                    confirmed++;
                    continue;
            }

            var line = lines[index];
            var transaction = Transaction.CreateImported(currentUser.Id, accountId, new ImportedData(
                keys[index], line.Amount, line.Date, Describe(line), false, null, false, null));
            if (!transaction.IsSuccess)
            {
                return Result.Failure<BillImportResultResponse>(BillImportErrors.InvalidLines);
            }

            created.Add(transaction.Value);
            if (status == BillLineStatus.Manual)
            {
                pairs.Add((matched!, transaction.Value));
            }
        }

        // The rules give a category to the new ones (D-113); a merge below gives the manual one's instead
        if (created.Count > 0)
        {
            var chooser = await categorizer.LoadAsync(cancellationToken);
            created.ForEach(transaction => transaction.Categorize(chooser.For(transaction)));
        }

        db.AddRange(created);
        await bills.AssignByDateAsync(accountId, created, cancellationToken);
        foreach (var (manual, imported) in pairs)
        {
            if (await merger.MergeAsync(manual, imported, cancellationToken) is null)
            {
                merged++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(new BillImportResultResponse(created.Count - merged, merged, confirmed, skipped));
    }

    /// <summary>An installment that was not typed comes in as the purchase of the month, with its mark (D-116).</summary>
    private static string Describe(BillLine line) =>
        line.InstallmentNumber is { } number ? $"{line.Description} ({number}/{line.InstallmentCount})" : line.Description;

    private async Task<IReadOnlyList<BillMatch>> ClassifyAsync(Guid accountId, IReadOnlyList<BillLine> lines, CancellationToken cancellationToken)
    {
        // A deleted transaction keeps its id, so a line the user deleted does not come back
        var knownKeys = (await db.Transactions
                .IgnoreQueryFilters([EntityConfiguration<Transaction>.SoftDeleteFilter])
                .Where(transaction => transaction.AccountId == accountId && transaction.ExternalId != null)
                .Select(transaction => transaction.ExternalId!)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        // Only the days the bill covers, with the margin of the matching rule
        var from = lines.Count > 0 ? lines.Min(line => line.Date).AddDays(-2) : DateOnly.MinValue;
        var to = lines.Count > 0 ? lines.Max(line => line.Date).AddDays(2) : DateOnly.MinValue;
        var transactions = await db.Transactions
            .Where(transaction => transaction.AccountId == accountId
                && ((transaction.Date >= from && transaction.Date <= to) || transaction.InstallmentPurchaseId != null))
            .ToListAsync(cancellationToken);

        var purchaseIds = transactions.Where(transaction => transaction.InstallmentPurchaseId is not null)
            .Select(transaction => transaction.InstallmentPurchaseId!.Value).Distinct().ToList();
        var counts = await db.InstallmentPurchases
            .Where(purchase => purchaseIds.Contains(purchase.Id))
            .ToDictionaryAsync(purchase => purchase.Id, purchase => purchase.Count, cancellationToken);

        return BillMatching.Classify(lines, BillLineKeys.For(lines), knownKeys, transactions, counts);
    }

    private Task<bool> IsCardAsync(Guid accountId, CancellationToken cancellationToken) =>
        db.CreditCards.AnyAsync(card => card.AccountId == accountId, cancellationToken);
}
