namespace PropertyManagement.Api.Contracts.Queries;

public sealed record MaintenanceRequestListItem(
    int Id,
    string Title,
    string Category,
    string Priority,
    string Status,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    int PropertyId,
    string PropertyName,
    string UnitNumber,
    int TenantId,
    string TenantName,
    int? TechnicianId,
    string? TechnicianName);
