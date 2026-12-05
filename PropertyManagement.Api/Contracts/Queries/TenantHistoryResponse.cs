namespace PropertyManagement.Api.Contracts.Queries;

public sealed record TenantHistoryResponse(
    int TenantId,
    string FullName,
    string Email,
    IReadOnlyList<TenantLeaseResponse> Leases,
    IReadOnlyList<TenantRequestResponse> Requests);

public sealed record TenantLeaseResponse(
    int LeaseId,
    int UnitId,
    string UnitNumber,
    int PropertyId,
    string PropertyName,
    DateTime StartDate,
    DateTime? EndDate,
    decimal MonthlyRent,
    bool IsCurrent);

public sealed record TenantRequestResponse(
    int Id,
    string Title,
    string Category,
    string Priority,
    string Status,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    string PropertyName,
    string UnitNumber,
    int VisitCount,
    decimal TotalVisitCost);
