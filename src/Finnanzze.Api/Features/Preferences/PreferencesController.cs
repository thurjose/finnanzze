using Finnanzze.Api.Common;
using Finnanzze.Domain.Preferences;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Preferences;

/// <summary>The same fields are read and saved, so one record serves both.</summary>
public sealed record PreferencesDto(ThemePreference Theme, BrandColor Color, LanguagePreference Language);

[Route("api/preferences")]
public sealed class PreferencesController(PreferencesService service) : ApiController
{
    [HttpGet]
    public async Task<PreferencesDto> Get(CancellationToken cancellationToken) =>
        await service.GetAsync(cancellationToken);

    [HttpPut]
    public async Task<PreferencesDto> Update(PreferencesDto request, CancellationToken cancellationToken) =>
        await service.UpdateAsync(request, cancellationToken);
}
