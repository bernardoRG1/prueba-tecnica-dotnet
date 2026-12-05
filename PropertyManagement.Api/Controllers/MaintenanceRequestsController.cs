using Microsoft.AspNetCore.Mvc;
using PropertyManagement.Api.Contracts;
using PropertyManagement.Api.Contracts.Queries;
using PropertyManagement.Api.Services;

namespace PropertyManagement.Api.Controllers;

[ApiController]
[Route("api/maintenance-requests")]
public sealed class MaintenanceRequestsController : ControllerBase
{
    private readonly MaintenanceRequestService _service;

    public MaintenanceRequestsController(MaintenanceRequestService service)
    {
        _service = service;
    }

    /// <summary>Listado paginado con filtros opcionales.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<MaintenanceRequestListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<MaintenanceRequestListItem>>> Search(
        [FromQuery] MaintenanceRequestFilter filter,
        CancellationToken cancellationToken)
    {
        return await _service.SearchAsync(filter, cancellationToken);
    }

    /// <summary>Crea una solicitud (reglas 1 y 2).</summary>
    [HttpPost]
    [ProducesResponseType<MaintenanceRequestResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceRequestResponse>> Create(
        CreateMaintenanceRequestRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateAsync(request, cancellationToken);

        return Created($"/api/maintenance-requests/{created.Id}", created);
    }

    /// <summary>Registra una visita (regla 6).</summary>
    [HttpPost("{id:int}/visits")]
    [ProducesResponseType<VisitResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VisitResponse>> AddVisit(
        int id,
        CreateVisitRequest request,
        CancellationToken cancellationToken)
    {
        var visit = await _service.AddVisitAsync(id, request, cancellationToken);

        return Created($"/api/maintenance-requests/{id}/visits/{visit.Id}", visit);
    }

    /// <summary>Cambia el estado (reglas 3, 4 y 5).</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<MaintenanceRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceRequestResponse>> ChangeStatus(
        int id,
        UpdateStatusRequest request,
        CancellationToken cancellationToken)
    {
        return await _service.ChangeStatusAsync(id, request, cancellationToken);
    }
}