using Finnanzze.Api.Data;
using Finnanzze.Api.Features.Pluggy;
using Finnanzze.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Rules;

/// <summary>
/// Loads, once per import, what is needed to give a category to the imported transactions: the user's rules,
/// mappings and categories, and Pluggy's category tree.
/// </summary>
public sealed partial class TransactionCategorizer(
    FinnanzzeDbContext db, PluggyClient pluggy, PluggyCategoryCatalogue catalogue, ILogger<TransactionCategorizer> logger)
{
    /// <remarks>
    /// When Pluggy's tree cannot be read, the import goes on without it: the rules still apply, and so do the
    /// user's mappings of the exact category, while the rest goes to the review.
    /// </remarks>
    public async Task<CategoryChooser> LoadAsync(CancellationToken cancellationToken)
    {
        // The owner filter of the context keeps every query to the current user (D-104)
        var rules = await db.CategoryRules.AsNoTracking()
            .OrderBy(rule => rule.Position).ThenBy(rule => rule.CreatedAt)
            .ToListAsync(cancellationToken);
        var mappings = await db.CategoryMappings.AsNoTracking().ToListAsync(cancellationToken);
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(category => category.CreatedAt).ThenBy(category => category.Id)
            .ToListAsync(cancellationToken);
        var tree = await LoadTreeAsync(cancellationToken);

        return CategoryChooser.Create(rules, mappings, tree.Select(PluggyCategoryCatalogue.ToNode), categories);
    }

    private async Task<IReadOnlyList<PluggyCategory>> LoadTreeAsync(CancellationToken cancellationToken)
    {
        if (!pluggy.IsConfigured)
        {
            return [];
        }

        try
        {
            return await catalogue.GetAsync(() => pluggy.GetCategoriesAsync(cancellationToken), cancellationToken);
        }
        catch (PluggyException exception)
        {
            LogTreeFailed(logger, exception.Status, exception.Code);
        }
        catch (HttpRequestException)
        {
            LogTreeFailed(logger, 0, "UNREACHABLE");
        }

        return [];
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Pluggy's categories could not be read: status {Status} and code {Code}")]
    private static partial void LogTreeFailed(ILogger logger, int status, string? code);
}
