using Microsoft.AspNetCore.Mvc;
using PropertyManagement.Api.Contracts.Reports;
using PropertyManagement.Api.Services;

namespace PropertyManagement.Api.Controllers;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly ReportService _service;

    public ReportsController(ReportService service)
    {
        _service = service;
    }

    /// <summary>Resumen por edificio en el rango de fechas (procedimiento almacenado).</summary>
    [HttpGet("properties-summary")]
    [ProducesResponseType<IReadOnlyList<PropertySummaryRow>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PropertySummaryRow>>> GetPropertiesSummary(
        [FromQuery] PropertiesSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await _service.GetPropertiesSummaryAsync(
            query.From!.Value,
            query.To!.Value,
            cancellationToken);

        return Ok(rows);
    }

    /// <summary>Carga de trabajo de los técnicos activos.</summary>
    [HttpGet("technicians-workload")]
    [ProducesResponseType<IReadOnlyList<TechnicianWorkloadRow>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TechnicianWorkloadRow>>> GetTechniciansWorkload(
        CancellationToken cancellationToken)
    {
        var rows = await _service.GetTechniciansWorkloadAsync(cancellationToken);

        return Ok(rows);
    }
}
