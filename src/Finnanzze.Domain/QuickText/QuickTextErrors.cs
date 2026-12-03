using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.QuickText;

public static class QuickTextErrors
{
    public static readonly DomainError NoAmount = new("quick_text.no_amount");
    public static readonly DomainError NoDescription = new("quick_text.no_description");
}
