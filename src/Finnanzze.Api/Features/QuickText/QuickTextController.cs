using Finnanzze.Api.Common;
using Finnanzze.Domain.QuickText;
using Finnanzze.Domain.Transactions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.QuickText;

public sealed record QuickTextRequest(string Text);

/// <summary>A suggestion to fill in the form: nothing is saved until the user confirms.</summary>
public sealed record QuickTextResponse(decimal Amount, string Description);

public sealed class QuickTextValidator : AbstractValidator<QuickTextRequest>
{
    public QuickTextValidator()
    {
        RuleFor(request => request.Text).MaximumLength(Transaction.DescriptionMaxLength).WithErrorCode("quick_text.too_long");
    }
}

[Route("api/quick-text")]
public sealed class QuickTextController : ApiController
{
    [HttpPost]
    public ActionResult<QuickTextResponse> Parse(QuickTextRequest request)
    {
        var result = QuickTextParser.Parse(request.Text);

        return result.IsSuccess
            ? new QuickTextResponse(result.Value.Amount, result.Value.Description)
            : Problem(result.Error);
    }
}
