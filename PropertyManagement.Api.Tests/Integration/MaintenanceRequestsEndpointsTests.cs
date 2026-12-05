using System.Net;
using System.Net.Http.Json;
using PropertyManagement.Api.Contracts;

namespace PropertyManagement.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public class MaintenanceRequestsEndpointsTests
{
    private const string BaseUrl = "/api/maintenance-requests";
    private const int InactiveTechnicianId = 5;

    private readonly HttpClient _client;

    public MaintenanceRequestsEndpointsTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Crear_InquilinoConContratoVigente_Devuelve201()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, NewRequest(unitId: 3, tenantId: 3));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<MaintenanceRequestResponse>();
        Assert.Equal("Abierta", created!.Status);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Crear_InquilinoDeOtraUnidad_Devuelve409()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, NewRequest(unitId: 3, tenantId: 4));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Crear_UnidadDesocupada_Devuelve409()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, NewRequest(unitId: 25, tenantId: 3));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Crear_UnidadInexistente_Devuelve404()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, NewRequest(unitId: 9999, tenantId: 3));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Crear_PrioridadInvalida_Devuelve400()
    {
        var request = NewRequest(unitId: 3, tenantId: 3);
        request.Priority = "Altisima";

        var response = await _client.PostAsJsonAsync(BaseUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CicloCompleto_HastaCerrada_GuardaFechaDeCierre()
    {
        var id = await CreateAsync();

        Assert.Equal(HttpStatusCode.OK, (await ChangeStatusAsync(id, "Asignada", technicianId: 1)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ChangeStatusAsync(id, "EnProgreso")).StatusCode);

        var visit = await _client.PostAsJsonAsync($"{BaseUrl}/{id}/visits",
            new { technicianId = 1, notes = "Se cambio el empaque", cost = 350.50m });
        Assert.Equal(HttpStatusCode.Created, visit.StatusCode);

        var close = await ChangeStatusAsync(id, "Cerrada");
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);

        var closed = await close.Content.ReadFromJsonAsync<MaintenanceRequestResponse>();
        Assert.Equal("Cerrada", closed!.Status);
        Assert.NotNull(closed.ClosedAt);
    }

    [Fact]
    public async Task Cerrar_SinVisitas_Devuelve409()
    {
        var id = await CreateAsync();
        await ChangeStatusAsync(id, "Asignada", technicianId: 1);
        await ChangeStatusAsync(id, "EnProgreso");

        var response = await ChangeStatusAsync(id, "Cerrada");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Transicion_DeAbiertaACerrada_Devuelve409()
    {
        var id = await CreateAsync();

        var response = await ChangeStatusAsync(id, "Cerrada");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Asignar_TecnicoInactivo_Devuelve409()
    {
        var id = await CreateAsync();

        var response = await ChangeStatusAsync(id, "Asignada", InactiveTechnicianId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Visita_CostoNegativo_Devuelve400()
    {
        var id = await CreateAsync();
        await ChangeStatusAsync(id, "Asignada", technicianId: 1);

        var response = await _client.PostAsJsonAsync($"{BaseUrl}/{id}/visits",
            new { technicianId = 1, notes = "Revision", cost = -10m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static CreateMaintenanceRequestRequest NewRequest(int unitId, int tenantId) => new()
    {
        UnitId = unitId,
        TenantId = tenantId,
        Title = "Fuga en cocina",
        Description = "Gotea la tuberia del fregadero",
        Category = "General",
        Priority = "Alta"
    };

    private async Task<int> CreateAsync()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, NewRequest(unitId: 3, tenantId: 3));
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<MaintenanceRequestResponse>();
        return created!.Id;
    }

    private Task<HttpResponseMessage> ChangeStatusAsync(int id, string status, int? technicianId = null) =>
        _client.PatchAsJsonAsync($"{BaseUrl}/{id}/status", new { status, technicianId });
}
