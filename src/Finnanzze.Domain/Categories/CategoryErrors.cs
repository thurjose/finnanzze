using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Categories;

public static class CategoryErrors
{
    public static readonly DomainError NotFound = new("category.not_found", DomainErrorKind.NotFound);
    public static readonly DomainError InvalidName = new("category.invalid_name");
    public static readonly DomainError InvalidIcon = new("category.invalid_icon");
    public static readonly DomainError InvalidColor = new("category.invalid_color");
}
