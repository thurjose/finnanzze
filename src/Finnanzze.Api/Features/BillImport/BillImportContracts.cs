using Finnanzze.Domain.BillImport;

namespace Finnanzze.Api.Features.BillImport;

/// <summary>A line of the bill as the preview shows it and the confirmation sends it back (D-116).</summary>
/// <param name="Date">Day of the purchase.</param>
/// <param name="Description">Text of the line, without the installment mark.</param>
/// <param name="Amount">Signed amount in reais: negative for a purchase, positive for a credit.</param>
/// <param name="InstallmentNumber">The k of "k of n", when it is an installment.</param>
/// <param name="InstallmentCount">The n of "k of n", when it is an installment.</param>
public sealed record BillImportLine(
    DateOnly Date,
    string Description,
    decimal Amount,
    int? InstallmentNumber = null,
    int? InstallmentCount = null);

/// <summary>A line of the preview with what will happen to it.</summary>
/// <param name="Line">What the bill says.</param>
/// <param name="IsForeign">The line also has an amount in dollars.</param>
/// <param name="Status">What the confirmation does with it.</param>
/// <param name="MatchedTransactionId">The manual transaction or installment it matches, when there is one.</param>
public sealed record BillPreviewLine(BillImportLine Line, bool IsForeign, BillLineStatus Status, Guid? MatchedTransactionId);

/// <summary>What the PDF says, before anything is saved.</summary>
/// <param name="DueDate">The due date printed on the bill.</param>
/// <param name="Total">The purchases minus the credits, to compare with the printed total, which the text lacks.</param>
/// <param name="Lines">The lines in the order printed.</param>
public sealed record BillPreviewResponse(DateOnly DueDate, decimal Total, IReadOnlyList<BillPreviewLine> Lines);

/// <summary>The lines of the preview, sent back as they came (D-116).</summary>
public sealed record ConfirmBillImportRequest(IReadOnlyList<BillImportLine> Lines);

/// <param name="Created">New transactions.</param>
/// <param name="Merged">Manual transactions the bill took the place of.</param>
/// <param name="Confirmed">Installments already typed that the bill confirmed.</param>
/// <param name="Skipped">Lines of an earlier import, left out.</param>
public sealed record BillImportResultResponse(int Created, int Merged, int Confirmed, int Skipped);
