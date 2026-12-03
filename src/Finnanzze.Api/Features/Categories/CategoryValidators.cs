using Finnanzze.Domain.Categories;
using FluentValidation;

namespace Finnanzze.Api.Features.Categories;

public sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryValidator()
    {
        RuleFor(request => request.Name).CategoryName();
        RuleFor(request => request.Icon).CategoryIcon();
        RuleFor(request => request.Color).CategoryColor();
    }
}

public sealed class UpdateCategoryValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryValidator()
    {
        RuleFor(request => request.Name).CategoryName();
        RuleFor(request => request.Icon).CategoryIcon();
        RuleFor(request => request.Color).CategoryColor();
    }
}

internal static class CategoryRules
{
    public static void CategoryName<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Must(name => name.Trim().Length is > 0 and <= Category.NameMaxLength)
            .WithErrorCode(CategoryErrors.InvalidName.Code);

    public static void CategoryIcon<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .MaximumLength(Category.IconMaxLength).WithErrorCode(CategoryErrors.InvalidIcon.Code)
            .Matches("^[a-z0-9-]+$").WithErrorCode(CategoryErrors.InvalidIcon.Code);

    public static void CategoryColor<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Matches("^#[0-9A-Fa-f]{6}$").WithErrorCode(CategoryErrors.InvalidColor.Code);
}
