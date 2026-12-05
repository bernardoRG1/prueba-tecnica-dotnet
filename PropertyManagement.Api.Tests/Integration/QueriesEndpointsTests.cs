using System.Net;
using System.Net.Http.Json;
using PropertyManagement.Api.Contracts.Queries;
using PropertyManagement.Api.Contracts.Reports;

namespace PropertyManagement.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public class QueriesEndpointsTests
{
    private readonly HttpClient _client;

    public QueriesEndpointsTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Unidades_EdificioSinContratos_SalenDesocupadas()
    {
        var units = await _client.GetFromJsonAsync<List<UnitWithTenantResponse>>("/api/properties/3/units");

        Assert.Equal(10, units!.Count);
        Assert.All(units, u => Assert.Null(u.CurrentTenant));
    }

    [Fact]
    public async Task Unidades_EdificioConContratos_TraenInquilinoVigente()
    {
        var units = await _client.GetFromJsonAsync<List<UnitWithTenantResponse>>("/api/properties/1/units");

        Assert.All(units!, u => Assert.NotNull(u.CurrentTenant));
    }

    [Fact]
    public async Task Unidades_EdificioInexistente_Devuelve404()
    {
        var response = await _client.GetAsync("/api/properties/999/units");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Listado_FiltraYPagina()
    {
        var page = await _client.GetFromJsonAsync<PagedResponse<MaintenanceRequestListItem>>(
            "/api/maintenance-requests?status=Cerrada&propertyId=1&page=1&pageSize=5");

        Assert.True(page!.Items.Count <= 5);
        Assert.True(page.TotalCount >= page.Items.Count);
        Assert.All(page.Items, r =>
        {
            Assert.Equal("Cerrada", r.Status);
            Assert.Equal(1, r.PropertyId);
            Assert.NotNull(r.TechnicianName);
        });
    }

    [Fact]
    public async Task Listado_PageSizeFueraDeRango_Devuelve400()
    {
        var response = await _client.GetAsync("/api/maintenance-requests?pageSize=500");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Historial_TraeContratosYSolicitudes()
    {
        var history = await _client.GetFromJsonAsync<TenantHistoryResponse>("/api/tenants/1/history");

        Assert.Contains(history!.Leases, l => l.IsCurrent);
        Assert.Contains(history.Leases, l => !l.IsCurrent);
        Assert.NotEmpty(history.Requests);
    }

    [Fact]
    public async Task ResumenPorEdificio_IncluyeTodosLosEdificiosYCuadraConElSeed()
    {
        var from = DateTime.UtcNow.AddYears(-1).ToString("yyyy-MM-dd");
        var to = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd");

        var rows = await _client.GetFromJsonAsync<List<PropertySummaryRow>>(
            $"/api/reports/properties-summary?from={from}&to={to}");

        Assert.Equal(3, rows!.Count);
        Assert.All(rows, r => Assert.True(r.TotalVisitCost >= 0));

        // El seed tiene 20 solicitudes cerradas, cada una con una visita.
        Assert.True(rows.Sum(r => r.ClosedRequests) >= 20);
        Assert.Contains(rows, r => r.OpenRequests == 0 && r.ClosedRequests == 0 && r.AvgResolutionHours is null);
    }

    [Fact]
    public async Task ResumenPorEdificio_SinFechas_Devuelve400()
    {
        var response = await _client.GetAsync("/api/reports/properties-summary");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CargaDeTecnicos_SoloActivosYOrdenadaPorCarga()
    {
        var rows = await _client.GetFromJsonAsync<List<TechnicianWorkloadRow>>("/api/reports/technicians-workload");

        Assert.Equal(4, rows!.Count);
        Assert.DoesNotContain(rows, r => r.TechnicianId == 5);
        Assert.Equal(rows.OrderByDescending(r => r.ActiveLoad).Select(r => r.ActiveLoad), rows.Select(r => r.ActiveLoad));
    }
}
