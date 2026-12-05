using Microsoft.EntityFrameworkCore;
using PropertyManagement.Api.Contracts.Reports;
using PropertyManagement.Api.Data;
using PropertyManagement.Api.Domain;

namespace PropertyManagement.Api.Services;

public sealed class ReportService
{
    private readonly AppDbContext _context;

    public ReportService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<PropertySummaryRow>> GetPropertiesSummaryAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var fromDate = from.Date;
        var toExclusive = to.Date.AddDays(1);

        // T-SQL a mano: [dbo].[usp_PropertiesSummary] se crea en la migración AddReportIndexesAndPropertiesSummaryProcedure.
        return await _context.Database
            .SqlQuery<PropertySummaryRow>(
                $"EXEC [dbo].[usp_PropertiesSummary] @From = {fromDate}, @To = {toExclusive}")
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TechnicianWorkloadRow>> GetTechniciansWorkloadAsync(
        CancellationToken cancellationToken)
    {
        var since = DateTime.UtcNow.AddMonths(-1);

        return await _context.Technicians
            .AsNoTracking()
            .Where(t => t.IsActive)
            .Select(t => new
            {
                t.Id,
                FullName = t.FirstName + " " + t.LastName,
                t.Specialty,
                Assigned = t.AssignedRequests.Count(r => r.Status == RequestStatus.Asignada),
                InProgress = t.AssignedRequests.Count(r => r.Status == RequestStatus.EnProgreso),
                VisitsLastMonth = t.Visits.Count(v => v.VisitDate >= since),
                TotalVisitCost = t.Visits.Sum(v => (decimal?)v.Cost) ?? 0
            })
            .OrderByDescending(x => x.Assigned + x.InProgress)
            .ThenByDescending(x => x.VisitsLastMonth)
            .ThenBy(x => x.FullName)
            .Select(x => new TechnicianWorkloadRow(
                x.Id,
                x.FullName,
                x.Specialty,
                x.Assigned,
                x.InProgress,
                x.Assigned + x.InProgress,
                x.VisitsLastMonth,
                x.TotalVisitCost))
            .ToListAsync(cancellationToken);
    }
}
