using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Finnanzze.Api.IntegrationTests.BillImport;

/// <summary>
/// A made-up bill with the layout the probe found on a real Bradesco PDF (D-116). The standard fonts of PdfPig take
/// no accents, so "Lancamentos" and "Cotacao" are written without them, which the reader accepts.
/// </summary>
public sealed class BillPdf
{
    private readonly List<(double Bottom, string? Day, string? Month, string Description, string Amount)> _rows = [];

    public string DueDate { get; init; } = "10/01/2027";

    public BillPdf Row(string description, string amount, string? day = null, string? month = null)
    {
        _rows.Add((434 - (_rows.Count * 40), day, month, description, amount));
        return this;
    }

    public byte[] Build()
    {
        var builder = new PdfDocumentBuilder();
        var regular = builder.AddStandard14Font(Standard14Font.Helvetica);
        var bold = builder.AddStandard14Font(Standard14Font.HelveticaBold);
        var page = builder.AddPage(PageSize.Letter);

        page.AddText("Fatura", 9, new PdfPoint(271, 738), regular);
        page.AddText($"Data de vencimento: {DueDate}", 9, new PdfPoint(213, 610), regular);
        foreach (var (text, left) in new[] { ("Data", 36), ("Lancamentos", 60), ("Cidade de Origem", 314), ("Valor (US$)", 400), ("Cotacao (US$)", 461), ("Valor (R$)", 531) })
        {
            page.AddText(text, 8, new PdfPoint(left, 484), bold);
        }

        foreach (var (bottom, day, month, description, amount) in _rows)
        {
            if (day is not null)
            {
                page.AddText(day, 10, new PdfPoint(43, bottom + 6), regular);
            }

            if (month is not null)
            {
                page.AddText(month, 8, new PdfPoint(41, bottom - 6), regular);
            }

            page.AddText(description, 8, new PdfPoint(103, bottom), regular);
            page.AddText(amount, 8, new PdfPoint(560 - (amount.Length * 4.4), bottom), regular);
        }

        return builder.Build();
    }

    /// <summary>A PDF with a page and no text, like the picture of a bill the phone app exports.</summary>
    public static byte[] WithoutText()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(PageSize.Letter);
        return builder.Build();
    }
}
