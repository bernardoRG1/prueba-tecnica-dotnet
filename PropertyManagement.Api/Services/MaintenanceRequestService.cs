using Microsoft.EntityFrameworkCore;
using PropertyManagement.Api.Contracts;
using PropertyManagement.Api.Contracts.Queries;
using PropertyManagement.Api.Data;
using PropertyManagement.Api.Domain;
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

    public async Task<PagedResponse<MaintenanceRequestListItem>> SearchAsync(
        MaintenanceRequestFilter filter,
        CancellationToken cancellationToken)
    {
        var query = _context.MaintenanceRequests.AsNoTracking();

        if (filter.Status is not null)
        {
            query = query.Where(r => r.Status == filter.Status);
        }

        if (filter.Priority is not null)
        {
            query = query.Where(r => r.Priority == filter.Priority);
        }

        if (filter.PropertyId is not null)
        {
            query = query.Where(r => r.Unit.PropertyId == filter.PropertyId);
        }

        // Las fechas se toman como días completos: To incluye todo ese día.
        if (filter.From is not null)
        {
            var from = filter.From.Value.Date;
            query = query.Where(r => r.CreatedAt >= from);
        }

        if (filter.To is not null)
        {
            var toExclusive = filter.To.Value.Date.AddDays(1);
            query = query.Where(r => r.CreatedAt < toExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new MaintenanceRequestListItem(
                r.Id,
                r.Title,
                r.Category,
                r.Priority,
                r.Status,
                r.CreatedAt,
                r.ClosedAt,
                r.Unit.PropertyId,
                r.Unit.Property.Name,
                r.Unit.UnitNumber,
                r.TenantId,
                r.Tenant.FirstName + " " + r.Tenant.LastName,
                r.TechnicianId,
                r.Technician == null ? null : r.Technician.FirstName + " " + r.Technician.LastName))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

        return new PagedResponse<MaintenanceRequestListItem>(
            items,
            filter.Page,
            filter.PageSize,
            totalCount,
            totalPages);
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
            Status = RequestStatus.Abierta,
            CreatedAt = DateTime.UtcNow
        };

        _context.MaintenanceRequests.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return ToResponse(entity);
    }

    public async Task<VisitResponse> AddVisitAsync(
        int requestId,
        CreateVisitRequest request,
        CancellationToken cancellationToken)
    {
        var maintenanceRequest = await _context.MaintenanceRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken)
            ?? throw new NotFoundException($"La solicitud {requestId} no existe.");

        var technician = await _context.Technicians
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TechnicianId, cancellationToken)
            ?? throw new NotFoundException($"El técnico {request.TechnicianId} no existe.");

        if (maintenanceRequest.Status is not (RequestStatus.Asignada or RequestStatus.EnProgreso))
        {
            throw new BusinessRuleException(
                $"Solo se registran visitas en solicitudes Asignada o EnProgreso; la solicitud {requestId} está {maintenanceRequest.Status}.");
        }

        if (!technician.IsActive)
        {
            throw new BusinessRuleException($"El técnico {technician.Id} no está activo.");
        }

        var now = DateTime.UtcNow;
        var visitDate = request.VisitDate?.ToUniversalTime() ?? now;

        if (visitDate < maintenanceRequest.CreatedAt || visitDate > now)
        {
            throw new BusinessRuleException(
                "La fecha de la visita debe estar entre la creación de la solicitud y hoy.");
        }

        var visit = new Visit
        {
            MaintenanceRequestId = requestId,
            TechnicianId = technician.Id,
            VisitDate = visitDate,
            Description = request.Notes.Trim(),
            Cost = request.Cost!.Value
        };

        _context.Visits.Add(visit);
        await _context.SaveChangesAsync(cancellationToken);

        return new VisitResponse(
            visit.Id,
            visit.MaintenanceRequestId,
            visit.TechnicianId,
            visit.VisitDate,
            visit.Description,
            visit.Cost);
    }

    public async Task<MaintenanceRequestResponse> ChangeStatusAsync(
        int requestId,
        UpdateStatusRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await _context.MaintenanceRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken)
            ?? throw new NotFoundException($"La solicitud {requestId} no existe.");

        var currentStatus = entity.Status;
        var newStatus = request.Status;

        if (!RequestStatus.CanTransition(currentStatus, newStatus))
        {
            throw new BusinessRuleException(
                $"No se puede pasar la solicitud {requestId} de {currentStatus} a {newStatus}.");
        }

        if (newStatus == RequestStatus.Asignada)
        {
            var technician = await _context.Technicians
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.TechnicianId, cancellationToken)
                ?? throw new NotFoundException($"El técnico {request.TechnicianId} no existe.");

            // Regla 4.
            if (!technician.IsActive)
            {
                throw new BusinessRuleException($"El técnico {technician.Id} no está activo.");
            }

            entity.TechnicianId = technician.Id;
        }

        if (newStatus == RequestStatus.Cerrada)
        {
            // Regla 5.
            var hasVisits = await _context.Visits
                .AnyAsync(v => v.MaintenanceRequestId == requestId, cancellationToken);

            if (!hasVisits)
            {
                throw new BusinessRuleException(
                    $"La solicitud {requestId} no se puede cerrar porque no tiene visitas.");
            }

            entity.ClosedAt = DateTime.UtcNow;
        }

        entity.Status = newStatus;

        // Solo actualiza si nadie cambió el estado mientras tanto.
        var updated = await _context.MaintenanceRequests
            .Where(r => r.Id == requestId && r.Status == currentStatus)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, entity.Status)
                .SetProperty(r => r.TechnicianId, entity.TechnicianId)
                .SetProperty(r => r.ClosedAt, entity.ClosedAt),
                cancellationToken);

        if (updated == 0)
        {
            throw new BusinessRuleException(
                $"La solicitud {requestId} cambió de estado mientras se procesaba; intente de nuevo.");
        }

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