using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Categories;

[Route("api/categories")]
public sealed class CategoriesController(CategoryService service) : ApiController
{
    [HttpGet]
    public async Task<IReadOnlyList<CategoryResponse>> List(CancellationToken cancellationToken) =>
        await service.ListAsync(cancellationToken);

    [HttpGet("frequent")]
    public async Task<IReadOnlyList<Guid>> ListFrequent(CancellationToken cancellationToken) =>
        await service.ListFrequentAsync(cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(id, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    [HttpPost]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryResponse>> Create(
        CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : Problem(result.Error);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> Update(
        Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, cancellationToken) is { } error ? Problem(error) : NoContent();
}
