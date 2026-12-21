using System.Linq.Expressions;
using Finnanzze.Api.Data;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Features.Rules;

/// <summary>The rules screen: create, edit, order and delete the categorization rules (D-065, D-113).</summary>
public sealed class CategoryRuleService(FinnanzzeDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<CategoryRuleResponse>> ListAsync(CancellationToken cancellationToken) =>
        await db.CategoryRules
            .OrderBy(rule => rule.Position).ThenBy(rule => rule.CreatedAt)
            .Select(Projection)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// A new rule goes to the top of the list, so the rule created from a correction wins over the older one that
    /// categorized wrong (D-065). It is then applied to the transactions without a category (D-114).
    /// </summary>
    public async Task<Result<SavedCategoryRuleResponse>> CreateAsync(SaveCategoryRuleRequest request, CancellationToken cancellationToken)
    {
        if (await CheckReferencesAsync(request, cancellationToken) is { } missing)
        {
            return Result.Failure<SavedCategoryRuleResponse>(missing);
        }

        var rule = CategoryRule.Create(currentUser.Id, 0, ToData(request));
        if (!rule.IsSuccess)
        {
            return Result.Failure<SavedCategoryRuleResponse>(rule.Error);
        }

        var others = await db.CategoryRules.ToListAsync(cancellationToken);
        others.ForEach(other => other.MoveTo(other.Position + 1));
        db.Add(rule.Value);

        var categorized = await ApplyAsync(rule.Value, cancellationToken);

        // A single save, so the new order and the categorized transactions are kept together
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(new SavedCategoryRuleResponse(ToResponse(rule.Value), categorized));
    }

    public async Task<Result<SavedCategoryRuleResponse>> UpdateAsync(
        Guid id, SaveCategoryRuleRequest request, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } rule)
        {
            return Result.Failure<SavedCategoryRuleResponse>(RuleErrors.NotFound);
        }

        if (await CheckReferencesAsync(request, cancellationToken) is { } missing)
        {
            return Result.Failure<SavedCategoryRuleResponse>(missing);
        }

        if (rule.Update(ToData(request)) is { } error)
        {
            return Result.Failure<SavedCategoryRuleResponse>(error);
        }

        var categorized = await ApplyAsync(rule, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(new SavedCategoryRuleResponse(ToResponse(rule), categorized));
    }

    /// <returns>The error that prevented the deletion, or null when the rule was deleted.</returns>
    /// <remarks>The positions of the others keep their gap: only their order matters.</remarks>
    public async Task<DomainError?> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } rule)
        {
            return RuleErrors.NotFound;
        }

        db.Remove(rule);
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    /// <summary>Puts the rules in the order given, which must list every rule of the user once.</summary>
    public async Task<Result<IReadOnlyList<CategoryRuleResponse>>> ReorderAsync(
        ReorderRulesRequest request, CancellationToken cancellationToken)
    {
        var rules = await db.CategoryRules.ToDictionaryAsync(rule => rule.Id, cancellationToken);

        if (request.Ids.Count != rules.Count || request.Ids.Distinct().Count() != rules.Count
            || !request.Ids.All(rules.ContainsKey))
        {
            return Result.Failure<IReadOnlyList<CategoryRuleResponse>>(RuleErrors.InvalidOrder);
        }

        for (var position = 0; position < request.Ids.Count; position++)
        {
            rules[request.Ids[position]].MoveTo(position);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(await ListAsync(cancellationToken));
    }

    /// <summary>
    /// Gives the rule's category to the transactions that match it and still have none (D-114): a category chosen
    /// by the user, or by another rule, never changes. A side of a transfer is not income nor expense, so it is
    /// left alone. The caller saves.
    /// </summary>
    /// <returns>How many transactions got the category.</returns>
    private async Task<int> ApplyAsync(CategoryRule rule, CancellationToken cancellationToken)
    {
        // The description is compared without accents, which the database does not do the same way, so the
        // matching runs here; the account narrows the rows when the rule has one
        var candidates = await db.Transactions
            .Where(transaction => transaction.CategoryId == null
                && (rule.AccountId == null || transaction.AccountId == rule.AccountId)
                && !db.Transfers.Any(transfer =>
                    transfer.OutgoingTransactionId == transaction.Id || transfer.IncomingTransactionId == transaction.Id))
            .ToListAsync(cancellationToken);

        var matched = candidates.Where(transaction => rule.Matches(RuleSubject.From(transaction))).ToList();
        matched.ForEach(transaction => transaction.Categorize(rule.CategoryId));
        return matched.Count;
    }

    /// <summary>The category, and the account when there is one, must be of the user (D-104).</summary>
    private async Task<DomainError?> CheckReferencesAsync(SaveCategoryRuleRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(category => category.Id == request.CategoryId, cancellationToken))
        {
            return RuleErrors.CategoryNotFound;
        }

        if (request.AccountId is { } accountId && !await db.Accounts.AnyAsync(account => account.Id == accountId, cancellationToken))
        {
            return RuleErrors.AccountNotFound;
        }

        return null;
    }

    private Task<CategoryRule?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.CategoryRules.SingleOrDefaultAsync(rule => rule.Id == id, cancellationToken);

    private static CategoryRuleData ToData(SaveCategoryRuleRequest request) => new(
        request.CategoryId,
        request.DescriptionContains,
        request.DescriptionStartsWith,
        request.CounterpartDocument,
        request.AccountId,
        request.Direction,
        request.MinAmount,
        request.MaxAmount);

    // The same shape is read by the database in the list and built in memory after a save
    private static readonly Expression<Func<CategoryRule, CategoryRuleResponse>> Projection = rule => new CategoryRuleResponse(
        rule.Id,
        rule.CategoryId,
        rule.Position,
        rule.DescriptionContains,
        rule.DescriptionStartsWith,
        rule.CounterpartDocument,
        rule.AccountId,
        rule.Direction,
        rule.MinAmount,
        rule.MaxAmount);

    private static readonly Func<CategoryRule, CategoryRuleResponse> ToResponse = Projection.Compile();
}
