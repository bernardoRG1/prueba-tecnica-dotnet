using Microsoft.AspNetCore.Mvc;
using PropertyManagement.Api.Contracts.Queries;
using PropertyManagement.Api.Services;

namespace PropertyManagement.Api.Controllers;

[ApiController]
[Route("api/tenants")]
public sealed class TenantsController : ControllerBase
{
    private readonly TenantService _service;

    public TenantsController(TenantService service)
    {
        _service = service;
    }

    /// <summary>Contratos y solicitudes del inquilino con el costo de visitas de cada una.</summary>
    [HttpGet("{id:int}/history")]
    [ProducesResponseType<TenantHistoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TenantHistoryResponse>> GetHistory(
        int id,
        CancellationToken cancellationToken)
    {
        return await _service.GetHistoryAsync(id, cancellationToken);
    }
}
