using Finnanzze.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Common;

[ApiController]
public abstract class ApiController : ControllerBase
{
    /// <summary>Turns an expected error into a ProblemDetails response with its code.</summary>
    protected ObjectResult Problem(DomainError error)
    {
        var statusCode = error.Kind switch
        {
            DomainErrorKind.NotFound => StatusCodes.Status404NotFound,
            DomainErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            DomainErrorKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

        return Problem(
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { [ProblemCodes.Extension] = error.Code });
    }
}
