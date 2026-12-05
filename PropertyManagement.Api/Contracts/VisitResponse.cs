namespace PropertyManagement.Api.Contracts;

public sealed record VisitResponse(
    int Id,
    int MaintenanceRequestId,
    int TechnicianId,
    DateTime VisitDate,
    string Notes,
    decimal Cost);
