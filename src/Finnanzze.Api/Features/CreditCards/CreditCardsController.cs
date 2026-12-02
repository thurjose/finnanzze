using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.CreditCards;

[Route("api/credit-cards")]
public sealed class CreditCardsController(CreditCardService service) : ApiController
{
    [HttpGet]
    public async Task<IReadOnlyList<CreditCardResponse>> List(CancellationToken cancellationToken) =>
        await service.ListAsync(cancellationToken);

    [HttpPut("{accountId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Save(
        Guid accountId, SaveCreditCardRequest request, CancellationToken cancellationToken) =>
        await service.SaveAsync(accountId, request, cancellationToken) is { } error ? Problem(error) : NoContent();

    [HttpGet("{accountId:guid}/bills")]
    public async Task<ActionResult<IReadOnlyList<BillResponse>>> ListBills(
        Guid accountId, CancellationToken cancellationToken)
    {
        var result = await service.ListBillsAsync(accountId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    [HttpPost("/api/bills/{billId:guid}/payments")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> PayBill(
        Guid billId, PayBillRequest request, CancellationToken cancellationToken) =>
        await service.PayBillAsync(billId, request, cancellationToken) is { } error ? Problem(error) : NoContent();
}
