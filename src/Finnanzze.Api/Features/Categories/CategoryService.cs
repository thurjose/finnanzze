using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Categories;

public sealed class CategoryService(FinnanzzeDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
{
    private const int FrequentCount = 6;
    private const int FrequentPeriodInDays = 90;

    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(category => category.Kind).ThenBy(category => category.Name)
            .ToListAsync(cancellationToken);

        return [.. categories.Select(category => category.ToResponse())];
    }

    /// <summary>The categories most used lately, to appear first in the quick panel.</summary>
    public async Task<IReadOnlyList<Guid>> ListFrequentAsync(CancellationToken cancellationToken)
    {
        var today = timeProvider.Today();
        var since = today.AddDays(-FrequentPeriodInDays);

        return await db.Transactions
            .Where(transaction => transaction.CategoryId != null && transaction.Date >= since && transaction.Date <= today)
            .GroupBy(transaction => transaction.CategoryId!.Value)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key)
            .Select(group => group.Key)
            .Take(FrequentCount)
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<CategoryResponse>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await FindAsync(id, cancellationToken) is { } category
            ? Result.Success(category.ToResponse())
            : Result.Failure<CategoryResponse>(CategoryErrors.NotFound);

    public async Task<Result<CategoryResponse>> CreateAsync(
        CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = Category.Create(currentUser.Id, request.Name, request.Kind, request.Icon, request.Color);

        if (!category.IsSuccess)
        {
            return Result.Failure<CategoryResponse>(category.Error);
        }

        db.Add(category.Value);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(category.Value.ToResponse());
    }

    public async Task<Result<CategoryResponse>> UpdateAsync(
        Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } category)
        {
            return Result.Failure<CategoryResponse>(CategoryErrors.NotFound);
        }

        if (category.Update(request.Name, request.Icon, request.Color) is { } error)
        {
            return Result.Failure<CategoryResponse>(error);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(category.ToResponse());
    }

    /// <summary>Deletes the category and leaves its transactions without one, so they can be reviewed.</summary>
    /// <returns>The error that prevented the deletion, or null when the category was deleted.</returns>
    public async Task<DomainError?> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } category)
        {
            return CategoryErrors.NotFound;
        }

        var transactions = await db.Transactions
            .Where(transaction => transaction.CategoryId == id)
            .ToListAsync(cancellationToken);

        transactions.ForEach(transaction => transaction.Categorize(null));

        // Its rules go away and its Pluggy categories go back to the review, so no import falls in it (D-115)
        db.RemoveRange(await db.CategoryRules.Where(rule => rule.CategoryId == id).ToListAsync(cancellationToken));
        var mappings = await db.CategoryMappings.Where(mapping => mapping.CategoryId == id).ToListAsync(cancellationToken);
        mappings.ForEach(mapping => mapping.ChangeTo(null));
        db.Remove(category);

        // A single save, so the category never disappears with something still pointing to it
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    private Task<Category?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Categories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
}
