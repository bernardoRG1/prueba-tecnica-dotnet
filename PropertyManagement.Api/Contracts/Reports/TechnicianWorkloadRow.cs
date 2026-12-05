namespace PropertyManagement.Api.Contracts.Reports;

public sealed record TechnicianWorkloadRow(
    int TechnicianId,
    string FullName,
    string Specialty,
    int AssignedRequests,
    int InProgressRequests,
    int ActiveLoad,
    int VisitsLastMonth,
    decimal TotalVisitCost);
