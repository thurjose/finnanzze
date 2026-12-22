using Finnanzze.Api.Common;
using Finnanzze.Domain.BillImport;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.BillImport;

/// <summary>The import of the PDF of a card bill (D-116), on the account of the card like the rest of its routes.</summary>
[Route("api/credit-cards/{accountId:guid}/bill-import")]
public sealed class BillImportController(BillImportService service) : ApiController
{
    /// <summary>A real bill has about 150 KB; 5 MB leaves room and keeps a large upload from filling the memory.</summary>
    public const int MaxFileBytes = 5 * 1024 * 1024;

    // The form adds a little around the file
    private const int MaxRequestBytes = MaxFileBytes + (64 * 1024);

    /// <summary>Reads the PDF and says what each line would become. Nothing is saved, not even the file.</summary>
    /// <param name="accountId">The account of the card.</param>
    /// <param name="file">The PDF of the bill.</param>
    /// <param name="password">The password of the PDF, when it has one; used only to open it.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    [HttpPost("preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ActionResult<BillPreviewResponse>> Preview(
        Guid accountId, IFormFile file, [FromForm] string? password, CancellationToken cancellationToken)
    {
        if (file.Length > MaxFileBytes)
        {
            return Problem(BillImportErrors.TooLarge);
        }

        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, cancellationToken);

        var result = await service.PreviewAsync(accountId, buffer.ToArray(), string.IsNullOrEmpty(password) ? null : password, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    /// <summary>Saves the lines of the preview, matched again against what the card has now.</summary>
    [HttpPost]
    public async Task<ActionResult<BillImportResultResponse>> Confirm(
        Guid accountId, ConfirmBillImportRequest request, CancellationToken cancellationToken)
    {
        var result = await service.ConfirmAsync(accountId, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }
}
