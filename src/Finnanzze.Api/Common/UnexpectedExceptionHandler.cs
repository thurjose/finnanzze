using Microsoft.AspNetCore.Diagnostics;

namespace Finnanzze.Api.Common;

/// <summary>Answers an unexpected exception without details and logs where it happened.</summary>
public sealed partial class UnexpectedExceptionHandler(
    IProblemDetailsService problemDetailsService, ILogger<UnexpectedExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The message is left out on purpose: it may repeat financial data
        LogUnexpectedException(logger, exception.GetType().FullName, exception.StackTrace);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = StatusCodes.Status500InternalServerError,
                Extensions = { [ProblemCodes.Extension] = ProblemCodes.Unexpected },
            },
        });
    }

    [LoggerMessage(LogLevel.Error, "Unexpected {ExceptionType} at {StackTrace}")]
    private static partial void LogUnexpectedException(ILogger logger, string? exceptionType, string? stackTrace);
}
