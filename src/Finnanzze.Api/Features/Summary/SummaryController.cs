using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Summary;

[Route("api/summary")]
public sealed class SummaryController(SummaryService service) : ApiController
{
    [HttpGet]
    public async Task<MonthSummaryResponse> GetCurrentMonth(CancellationToken cancellationToken) =>
        await service.GetCurrentMonthAsync(cancellationToken);
}
