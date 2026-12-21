using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Rules;

[Route("api/category-rules")]
public sealed class CategoryRulesController(CategoryRuleService service) : ApiController
{
    /// <summary>The rules in their order: the first that matches gives the category.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<CategoryRuleResponse>> List(CancellationToken cancellationToken) =>
        await service.ListAsync(cancellationToken);

    /// <summary>Adds a rule at the top of the list and applies it to the transactions without a category.</summary>
    [HttpPost]
    [ProducesResponseType<SavedCategoryRuleResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SavedCategoryRuleResponse>> Create(
        SaveCategoryRuleRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(List), null, result.Value)
            : Problem(result.Error);
    }

    /// <summary>Changes a rule and applies it to the transactions without a category.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SavedCategoryRuleResponse>> Update(
        Guid id, SaveCategoryRuleRequest request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, cancellationToken) is { } error ? Problem(error) : NoContent();

    /// <summary>Puts the rules in a new order; the list must have every rule once.</summary>
    [HttpPut("order")]
    public async Task<ActionResult<IReadOnlyList<CategoryRuleResponse>>> Reorder(
        ReorderRulesRequest request, CancellationToken cancellationToken)
    {
        var result = await service.ReorderAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }
}
