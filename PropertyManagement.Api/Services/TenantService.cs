using Microsoft.EntityFrameworkCore;
using PropertyManagement.Api.Contracts.Queries;
using PropertyManagement.Api.Data;
using PropertyManagement.Api.Exceptions;

namespace PropertyManagement.Api.Services;

public sealed class TenantService
{
    private readonly AppDbContext _context;

    public TenantService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TenantHistoryResponse> GetHistoryAsync(
        int tenantId,
        CancellationToken cancellationToken)
    {
        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new NotFoundException($"El inquilino {tenantId} no existe.");

        var today = DateTime.UtcNow.Date;

        var leases = await _context.Leases
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId)
            .OrderByDescending(l => l.StartDate)
            .Select(l => new TenantLeaseResponse(
                l.Id,
                l.UnitId,
                l.Unit.UnitNumber,
                l.Unit.PropertyId,
                l.Unit.Property.Name,
                l.StartDate,
                l.EndDate,
                l.MonthlyRent,
                l.StartDate <= today && (l.EndDate == null || l.EndDate >= today)))
            .ToListAsync(cancellationToken);

        var requests = await _context.MaintenanceRequests
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new TenantRequestResponse(
                r.Id,
                r.Title,
                r.Category,
                r.Priority,
                r.Status,
                r.CreatedAt,
                r.ClosedAt,
                r.Unit.Property.Name,
                r.Unit.UnitNumber,
                r.Visits.Count(),
                r.Visits.Sum(v => (decimal?)v.Cost) ?? 0))
            .ToListAsync(cancellationToken);

        return new TenantHistoryResponse(
            tenant.Id,
            $"{tenant.FirstName} {tenant.LastName}",
            tenant.Email,
            leases,
            requests);
    }
}
