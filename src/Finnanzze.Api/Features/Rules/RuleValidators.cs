using Finnanzze.Domain.Common;
using Finnanzze.Domain.Rules;
using FluentValidation;

namespace Finnanzze.Api.Features.Rules;

/// <summary>
/// The same limits as the domain, checked per field so the screen can point to the wrong one. A rule without any
/// condition is caught by the domain, since it is about the whole rule.
/// </summary>
public sealed class SaveCategoryRuleValidator : AbstractValidator<SaveCategoryRuleRequest>
{
    public SaveCategoryRuleValidator()
    {
        RuleFor(request => request.DescriptionContains).RuleText();
        RuleFor(request => request.DescriptionStartsWith).RuleText();
        RuleFor(request => request.CounterpartDocument)
            .Must(document => string.IsNullOrWhiteSpace(document) || document.Count(char.IsDigit) is 11 or CategoryRule.DocumentMaxLength)
            .WithErrorCode(RuleErrors.InvalidDocument.Code);
        RuleFor(request => request.Direction).IsInEnum();
        RuleFor(request => request.MinAmount).RuleAmount();
        RuleFor(request => request.MaxAmount).RuleAmount();
        RuleFor(request => request.MaxAmount)
            .Must((request, max) => max >= request.MinAmount)
            .When(request => request.MinAmount is not null && request.MaxAmount is not null)
            .WithErrorCode(RuleErrors.InvalidAmountRange.Code);
    }
}

internal static class RuleRules
{
    public static void RuleText<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.Must(text => text is null || text.Trim().Length <= CategoryRule.TextMaxLength)
            .WithErrorCode(RuleErrors.InvalidText.Code);

    public static void RuleAmount<T>(this IRuleBuilderInitial<T, decimal?> rule) =>
        rule.Must(amount => amount is null || (amount >= 0 && Money.IsWholeCents(amount.Value)))
            .WithErrorCode(RuleErrors.InvalidAmountRange.Code);
}
