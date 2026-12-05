using Microsoft.EntityFrameworkCore;
using PropertyManagement.Api.Contracts.Queries;
using PropertyManagement.Api.Data;
using PropertyManagement.Api.Exceptions;

namespace PropertyManagement.Api.Services;

public sealed class PropertyService
{
    private readonly AppDbContext _context;

    public PropertyService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<UnitWithTenantResponse>> GetUnitsAsync(
        int propertyId,
        CancellationToken cancellationToken)
    {
        var propertyExists = await _context.Properties
            .AnyAsync(p => p.Id == propertyId, cancellationToken);

        if (!propertyExists)
        {
            throw new NotFoundException($"El edificio {propertyId} no existe.");
        }

        var today = DateTime.UtcNow.Date;

        return await _context.Units
            .AsNoTracking()
            .Where(u => u.PropertyId == propertyId)
            .OrderBy(u => u.Floor)
            .ThenBy(u => u.UnitNumber)
            .Select(u => new UnitWithTenantResponse(
                u.Id,
                u.UnitNumber,
                u.Floor,
                u.Type,
                u.IsActive,
                u.Leases
                    .Where(l => l.StartDate <= today && (l.EndDate == null || l.EndDate >= today))
                    .OrderByDescending(l => l.StartDate)
                    .Select(l => new CurrentTenantResponse(
                        l.TenantId,
                        l.Tenant.FirstName + " " + l.Tenant.LastName,
                        l.Tenant.Email,
                        l.Id,
                        l.StartDate,
                        l.EndDate))
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }
}
