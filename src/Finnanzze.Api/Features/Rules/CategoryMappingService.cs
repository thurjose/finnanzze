using Finnanzze.Api.Data;
using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Rules;
using Finnanzze.Domain.Sync;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Rules;

/// <summary>
/// The mapping screen (D-064): every category of Pluggy's tree and the category of the user it becomes. A change
/// applies to the next imports only; the transactions already imported keep their category.
/// </summary>
public sealed partial class CategoryMappingService(
    FinnanzzeDbContext db,
    ICurrentUser currentUser,
    PluggyClient pluggy,
    PluggyCategoryCatalogue catalogue,
    ILogger<CategoryMappingService> logger)
{
    public async Task<Result<IReadOnlyList<CategoryMappingResponse>>> ListAsync(CancellationToken cancellationToken)
    {
        var tree = await LoadTreeAsync(cancellationToken);
        if (!tree.IsSuccess)
        {
            return Result.Failure<IReadOnlyList<CategoryMappingResponse>>(tree.Error);
        }

        var resolver = await LoadResolverAsync(tree.Value, cancellationToken);
        return Result.Success<IReadOnlyList<CategoryMappingResponse>>(
            [.. tree.Value.OrderBy(category => category.Id, StringComparer.Ordinal).Select(category => ToResponse(category, resolver))]);
    }

    /// <summary>Creates or changes the user's mapping of a Pluggy category; no category sends it to the review.</summary>
    public async Task<Result<CategoryMappingResponse>> UpdateAsync(
        string pluggyCategoryId, UpdateCategoryMappingRequest request, CancellationToken cancellationToken)
    {
        var tree = await LoadTreeAsync(cancellationToken);
        if (!tree.IsSuccess)
        {
            return Result.Failure<CategoryMappingResponse>(tree.Error);
        }

        if (tree.Value.FirstOrDefault(category => category.Id == pluggyCategoryId) is not { } pluggyCategory)
        {
            return Result.Failure<CategoryMappingResponse>(RuleErrors.MappingNotFound);
        }

        if (request.CategoryId is { } categoryId
            && !await db.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
        {
            return Result.Failure<CategoryMappingResponse>(RuleErrors.CategoryNotFound);
        }

        var mapping = await db.CategoryMappings
            .SingleOrDefaultAsync(mapping => mapping.PluggyCategoryId == pluggyCategoryId, cancellationToken);
        if (mapping is null)
        {
            db.Add(CategoryMapping.Create(currentUser.Id, pluggyCategoryId, request.CategoryId));
        }
        else
        {
            mapping.ChangeTo(request.CategoryId);
        }

        await db.SaveChangesAsync(cancellationToken);

        var resolver = await LoadResolverAsync(tree.Value, cancellationToken);
        return Result.Success(ToResponse(pluggyCategory, resolver));
    }

    private async Task<Result<IReadOnlyList<PluggyCategory>>> LoadTreeAsync(CancellationToken cancellationToken)
    {
        if (!pluggy.IsConfigured)
        {
            return Result.Failure<IReadOnlyList<PluggyCategory>>(SyncErrors.NotConfigured);
        }

        try
        {
            return Result.Success(await catalogue.GetAsync(() => pluggy.GetCategoriesAsync(cancellationToken), cancellationToken));
        }
        catch (PluggyException exception)
        {
            LogTreeFailed(logger, exception.Status, exception.Code);
        }
        catch (HttpRequestException)
        {
            LogTreeFailed(logger, 0, "UNREACHABLE");
        }

        return Result.Failure<IReadOnlyList<PluggyCategory>>(SyncErrors.ImportFailed);
    }

    // The owner filter of the context keeps the mappings and the categories to the current user (D-104)
    private async Task<CategoryMappingResolver> LoadResolverAsync(
        IReadOnlyList<PluggyCategory> tree, CancellationToken cancellationToken)
    {
        var mappings = await db.CategoryMappings.AsNoTracking().ToListAsync(cancellationToken);
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(category => category.CreatedAt).ThenBy(category => category.Id)
            .ToListAsync(cancellationToken);

        return new CategoryMappingResolver(tree.Select(PluggyCategoryCatalogue.ToNode), mappings, categories);
    }

    /// <remarks>
    /// The category shown is the one an import would give, including what a child takes from its parent. It is a
    /// suggestion while the user has not mapped this exact category and it leads to a category.
    /// </remarks>
    private static CategoryMappingResponse ToResponse(PluggyCategory category, CategoryMappingResolver resolver)
    {
        var choice = resolver.Resolve(category.Id);

        return new CategoryMappingResponse(
            category.Id,
            string.IsNullOrWhiteSpace(category.DescriptionTranslated) ? category.Description : category.DescriptionTranslated,
            category.Description,
            string.IsNullOrEmpty(category.ParentId) ? null : category.ParentId,
            choice.CategoryId,
            IsSuggestion: !choice.ChosenByUser && choice.CategoryId is not null);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Pluggy's categories could not be read: status {Status} and code {Code}")]
    private static partial void LogTreeFailed(ILogger logger, int status, string? code);
}
