using Finnanzze.Domain.Categories;

namespace Finnanzze.Api.Features.Categories;

public sealed record CreateCategoryRequest(string Name, CategoryKind Kind, string Icon, string Color);

public sealed record UpdateCategoryRequest(string Name, string Icon, string Color);

public sealed record CategoryResponse(Guid Id, string Name, CategoryKind Kind, string Icon, string Color);

internal static class CategoryMapping
{
    public static CategoryResponse ToResponse(this Category category) =>
        new(category.Id, category.Name, category.Kind, category.Icon, category.Color);
}
