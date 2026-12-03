using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Installments;

[Route("api/installment-purchases")]
public sealed class InstallmentsController(InstallmentService service) : ApiController
{
    [HttpGet]
    public async Task<IReadOnlyList<InstallmentPurchaseResponse>> ListOngoing(CancellationToken cancellationToken) =>
        await service.ListOngoingAsync(cancellationToken);

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Create(
        CreateInstallmentPurchaseRequest request, CancellationToken cancellationToken) =>
        await service.CreateAsync(request, cancellationToken) is { } error ? Problem(error) : NoContent();

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        Guid id, [FromQuery] DeleteScope scope, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, scope, cancellationToken) is { } error ? Problem(error) : NoContent();
}
