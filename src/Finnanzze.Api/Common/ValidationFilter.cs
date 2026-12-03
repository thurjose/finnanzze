using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Finnanzze.Api.Common;

/// <summary>Runs the validator of each request object, when there is one, before the action.</summary>
public sealed class ValidationFilter(IServiceProvider services, ProblemDetailsFactory problemDetailsFactory)
    : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values.OfType<object>())
        {
            if (services.GetService(typeof(IValidator<>).MakeGenericType(argument.GetType())) is not IValidator validator)
            {
                continue;
            }

            var result = await validator.ValidateAsync(
                new ValidationContext<object>(argument), context.HttpContext.RequestAborted);

            if (!result.IsValid)
            {
                // Only codes go back: messages are translated by the front-end and never repeat what was sent
                var errors = new ModelStateDictionary();

                foreach (var failure in result.Errors)
                {
                    var field = char.ToLowerInvariant(failure.PropertyName[0]) + failure.PropertyName[1..];
                    errors.AddModelError(field, failure.ErrorCode);
                }

                // The factory adds the trace id, which links the response to the logs
                var problem = problemDetailsFactory.CreateValidationProblemDetails(
                    context.HttpContext, errors, StatusCodes.Status400BadRequest);
                problem.Extensions[ProblemCodes.Extension] = ProblemCodes.ValidationFailed;

                context.Result = new BadRequestObjectResult(problem);
                return;
            }
        }

        await next();
    }
}
