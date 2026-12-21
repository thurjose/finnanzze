using Finnanzze.Api.Common;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Pluggy;

[Route("api/pluggy/settings")]
public sealed class PluggySettingsController(PluggySettingsService service) : ApiController
{
    [HttpGet]
    public async Task<PluggySettingsResponse> Get(CancellationToken cancellationToken) =>
        await service.GetAsync(cancellationToken);

    [HttpPut]
    public async Task<PluggySettingsResponse> Update(UpdatePluggySettingsRequest request, CancellationToken cancellationToken) =>
        await service.UpdateAsync(request, cancellationToken);
}
