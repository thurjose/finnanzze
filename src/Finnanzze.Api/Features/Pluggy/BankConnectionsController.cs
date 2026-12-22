using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Pluggy;

[Route("api/bank-connections")]
public sealed class BankConnectionsController(BankConnectionService service) : ApiController
{
    [HttpGet]
    public async Task<BankConnectionsResponse> List(CancellationToken cancellationToken) =>
        await service.ListAsync(cancellationToken);

    [HttpPost]
    [ProducesResponseType<BankConnectionResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<BankConnectionResponse>> Create(
        CreateBankConnectionRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);
        return result.IsSuccess ? Created($"/api/bank-connections/{result.Value.Id}", result.Value) : Problem(result.Error);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BankConnectionResponse>> Update(
        Guid id, UpdateBankConnectionRequest request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    /// <summary>After renewing the authorization, which can give the connection a new item id.</summary>
    [HttpPut("{id:guid}/item")]
    public async Task<ActionResult<BankConnectionResponse>> ChangeItem(
        Guid id, ChangeItemRequest request, CancellationToken cancellationToken)
    {
        var result = await service.ChangeItemAsync(id, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, cancellationToken) is { } error ? Problem(error) : NoContent();

    /// <summary>Reads Pluggy now. Pluggy itself refreshes from the bank once a day.</summary>
    [HttpPost("{id:guid}/sync")]
    public async Task<ActionResult<BankConnectionResponse>> Sync(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.SyncAsync(id, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    [HttpGet("{id:guid}/runs")]
    public async Task<ActionResult<IReadOnlyList<SyncRunResponse>>> ListRuns(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.ListRunsAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    [HttpPut("{id:guid}/accounts/{accountId:guid}")]
    public async Task<ActionResult<BankConnectionResponse>> Choose(
        Guid id, Guid accountId, ChooseExternalAccountRequest request, CancellationToken cancellationToken)
    {
        var result = await service.ChooseAsync(id, accountId, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }
}
