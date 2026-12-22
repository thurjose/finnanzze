using Finnanzze.Domain.BillImport;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;
using FluentValidation;

namespace Finnanzze.Api.Features.BillImport;

/// <summary>The lines come back from the front, so they are checked like any other input.</summary>
public sealed class ConfirmBillImportValidator : AbstractValidator<ConfirmBillImportRequest>
{
    // A bill has a few dozen lines; the limit only keeps a request from being huge
    public const int MaxLines = 1000;

    public ConfirmBillImportValidator()
    {
        RuleFor(request => request.Lines)
            .Must(lines => lines.Count <= MaxLines)
            .WithErrorCode(BillImportErrors.InvalidLines.Code);
        RuleForEach(request => request.Lines)
            .Must(IsValid)
            .WithErrorCode(BillImportErrors.InvalidLines.Code);
    }

    private static bool IsValid(BillImportLine line) =>
        !string.IsNullOrWhiteSpace(line.Description)
        && line.Description.Trim().Length <= Transaction.DescriptionMaxLength
        && line.Amount != 0
        && Money.IsWholeCents(line.Amount)
        && line.Date >= Transaction.MinDate
        && line.Date <= Transaction.MaxDate
        && (line.InstallmentNumber, line.InstallmentCount) switch
        {
            (null, null) => true,
            ({ } number, { } count) => number >= 1 && count is >= 2 and <= 99 && number <= count,
            _ => false,
        };
}
