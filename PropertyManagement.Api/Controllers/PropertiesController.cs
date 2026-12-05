using Microsoft.AspNetCore.Mvc;
using PropertyManagement.Api.Contracts.Queries;
using PropertyManagement.Api.Services;

namespace PropertyManagement.Api.Controllers;

[ApiController]
[Route("api/properties")]
public sealed class PropertiesController : ControllerBase
{
    private readonly PropertyService _service;

    public PropertiesController(PropertyService service)
    {
        _service = service;
    }

    /// <summary>Unidades del edificio con su inquilino vigente.</summary>
    [HttpGet("{id:int}/units")]
    [ProducesResponseType<IReadOnlyList<UnitWithTenantResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<UnitWithTenantResponse>>> GetUnits(
        int id,
        CancellationToken cancellationToken)
    {
        var units = await _service.GetUnitsAsync(id, cancellationToken);

        return Ok(units);
    }
}
