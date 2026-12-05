using Microsoft.EntityFrameworkCore;
using PropertyManagement.Api.Contracts;
using PropertyManagement.Api.Data;
using PropertyManagement.Api.Exceptions;
using PropertyManagement.Api.Models;

namespace PropertyManagement.Api.Services;

public sealed class MaintenanceRequestService
{
    private readonly AppDbContext _context;

    public MaintenanceRequestService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<MaintenanceRequestResponse> CreateAsync(
        CreateMaintenanceRequestRequest request,
        CancellationToken cancellationToken)
    {
        var unit = await _context.Units
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == request.UnitId, cancellationToken)
            ?? throw new NotFoundException($"La unidad {request.UnitId} no existe.");

        var tenantExists = await _context.Tenants
            .AnyAsync(t => t.Id == request.TenantId, cancellationToken);

        if (!tenantExists)
        {
            throw new NotFoundException($"El inquilino {request.TenantId} no existe.");
        }

        if (!unit.IsActive)
        {
            throw new BusinessRuleException($"La unidad {unit.Id} no está activa.");
        }

        // Regla 1: vigente = inicio <= hoy y (sin fin o fin >= hoy); máximo uno por unidad.
        var today = DateTime.UtcNow.Date;

        var currentTenantIds = await _context.Leases
            .Where(l =>
                l.UnitId == request.UnitId &&
                l.StartDate <= today &&
                (l.EndDate == null || l.EndDate >= today))
            .Select(l => l.TenantId)
            .ToListAsync(cancellationToken);

        if (currentTenantIds.Count == 0)
        {
            throw new BusinessRuleException(
                $"La unidad {unit.Id} no tiene un contrato vigente.");
        }

        if (currentTenantIds.Count > 1)
        {
            throw new BusinessRuleException(
                $"La unidad {unit.Id} tiene más de un contrato vigente; revise sus contratos.");
        }

        // Regla 2: solo el inquilino con contrato vigente puede crear la solicitud.
        if (currentTenantIds[0] != request.TenantId)
        {
            throw new BusinessRuleException(
                $"El inquilino {request.TenantId} no tiene un contrato vigente en la unidad {unit.Id}.");
        }

        var entity = new MaintenanceRequest
        {
            UnitId = request.UnitId,
            TenantId = request.TenantId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Category = request.Category,
            Priority = request.Priority,
            Status = "Abierta",
            CreatedAt = DateTime.UtcNow
        };

        _context.MaintenanceRequests.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return ToResponse(entity);
    }

    private static MaintenanceRequestResponse ToResponse(MaintenanceRequest r) =>
        new(
            r.Id,
            r.UnitId,
            r.TenantId,
            r.TechnicianId,
            r.Title,
            r.Description,
            r.Category,
            r.Priority,
            r.Status,
            r.CreatedAt,
            r.ClosedAt);
}