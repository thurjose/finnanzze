using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Finnanzze.Api.Security;

/// <summary>Refuses requests that change data and do not prove that they came from our own pages.</summary>
public sealed class AntiforgeryFilter(IAntiforgery antiforgery, ProblemDetailsFactory problemDetailsFactory)
    : IAsyncAuthorizationFilter
{
    /// <summary>Cookie that the front-end reads to send its value back in the header.</summary>
    public const string CookieName = "XSRF-TOKEN";
    public const string HeaderName = "X-XSRF-TOKEN";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // Only an endpoint called by another server, which proves itself in its own way, opts out with
        // [IgnoreAntiforgeryToken]: the Pluggy webhook, which checks the signature of each request
        if (context.FindEffectivePolicy<IAntiforgeryPolicy>() is IgnoreAntiforgeryTokenAttribute)
        {
            return;
        }

        // Safe methods, such as GET, are always valid here
        if (await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            return;
        }

        var problem = problemDetailsFactory.CreateProblemDetails(context.HttpContext, StatusCodes.Status400BadRequest);
        problem.Extensions[ProblemCodes.Extension] = ProblemCodes.InvalidAntiforgery;
        context.Result = new BadRequestObjectResult(problem);
    }
}
