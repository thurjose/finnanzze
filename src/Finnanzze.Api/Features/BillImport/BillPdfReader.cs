using Finnanzze.Domain.BillImport;
using Finnanzze.Domain.Common;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Exceptions;

namespace Finnanzze.Api.Features.BillImport;

/// <summary>
/// Turns a PDF into the words the domain reads (D-116). The file and the password stay in memory for this call only:
/// nothing is saved, and neither goes to a log.
/// </summary>
public static class BillPdfReader
{
    public static Result<IReadOnlyList<BillWord>> Read(byte[] pdf, string? password)
    {
        try
        {
            using var document = password is null
                ? PdfDocument.Open(pdf)
                : PdfDocument.Open(pdf, new ParsingOptions { Password = password });

            IReadOnlyList<BillWord> words = [.. document.GetPages().SelectMany(page => page.GetWords().Select(word =>
                new BillWord(page.Number, word.BoundingBox.Left, word.BoundingBox.Right, word.BoundingBox.Bottom, word.Text)))];
            return Result.Success(words);
        }
        catch (PdfDocumentEncryptedException)
        {
            return Result.Failure<IReadOnlyList<BillWord>>(
                string.IsNullOrEmpty(password) ? BillImportErrors.PasswordRequired : BillImportErrors.WrongPassword);
        }
        catch (Exception exception) when (exception is PdfDocumentFormatException or InvalidOperationException or ArgumentException
            or IndexOutOfRangeException or InvalidCastException or NullReferenceException or FormatException)
        {
            // A damaged file, or one that is not a PDF, fails somewhere inside the library: the user gets one clear code
            return Result.Failure<IReadOnlyList<BillWord>>(BillImportErrors.InvalidFile);
        }
    }
}
