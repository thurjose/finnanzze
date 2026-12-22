using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Rules;

[Route("api/category-mappings")]
public sealed class CategoryMappingsController(CategoryMappingService service) : ApiController
{
    /// <summary>Every category of Pluggy and the category of the user it becomes.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryMappingResponse>>> List(CancellationToken cancellationToken)
    {
        var result = await service.ListAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    /// <summary>Changes the category a Pluggy category becomes; none sends its transactions to the review.</summary>
    [HttpPut("{pluggyCategoryId}")]
    public async Task<ActionResult<CategoryMappingResponse>> Update(
        string pluggyCategoryId, UpdateCategoryMappingRequest request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(pluggyCategoryId, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }
}
