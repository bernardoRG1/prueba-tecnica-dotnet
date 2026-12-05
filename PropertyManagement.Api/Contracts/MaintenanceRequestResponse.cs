namespace PropertyManagement.Api.Contracts;

public sealed record MaintenanceRequestResponse(
    int Id,
    int UnitId,
    int TenantId,
    int? TechnicianId,
    string Title,
    string Description,
    string Category,
    string Priority,
    string Status,
    DateTime CreatedAt,
    DateTime? ClosedAt);