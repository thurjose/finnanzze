using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Review;

[Route("api/review")]
public sealed class ReviewController(ReviewService service) : ApiController
{
    /// <summary>What waits for the user after the syncs (D-113), worked out now (D-114).</summary>
    [HttpGet]
    public async Task<ReviewResponse> Get(CancellationToken cancellationToken) =>
        await service.GetAsync(cancellationToken);

    /// <summary>Merges a manual transaction with the imported one the user picked (D-068).</summary>
    [HttpPost("merges")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Merge(MergeRequest request, CancellationToken cancellationToken) =>
        await service.MergeAsync(request, cancellationToken) is { } error ? Problem(error) : NoContent();

    /// <summary>Confirms a suggested transfer between own accounts (D-011).</summary>
    [HttpPost("transfers")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmTransfer(TransferPairRequest request, CancellationToken cancellationToken) =>
        await service.ConfirmTransferAsync(request, cancellationToken) is { } error ? Problem(error) : NoContent();

    /// <summary>Stops suggesting a pair that is not a transfer.</summary>
    [HttpPost("transfers/dismiss")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DismissTransfer(TransferPairRequest request, CancellationToken cancellationToken) =>
        await service.DismissTransferAsync(request, cancellationToken) is { } error ? Problem(error) : NoContent();

    /// <summary>Stops asking about a manual transaction that has no pair at Pluggy.</summary>
    [HttpPost("unmatched/{id:guid}/keep")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> KeepWithoutMatch(Guid id, CancellationToken cancellationToken) =>
        await service.KeepWithoutMatchAsync(id, cancellationToken) is { } error ? Problem(error) : NoContent();
}
