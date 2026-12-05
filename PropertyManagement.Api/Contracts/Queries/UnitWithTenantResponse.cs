namespace PropertyManagement.Api.Contracts.Queries;

public sealed record UnitWithTenantResponse(
    int Id,
    string UnitNumber,
    int Floor,
    string Type,
    bool IsActive,
    CurrentTenantResponse? CurrentTenant);

public sealed record CurrentTenantResponse(
    int TenantId,
    string FullName,
    string Email,
    int LeaseId,
    DateTime StartDate,
    DateTime? EndDate);
