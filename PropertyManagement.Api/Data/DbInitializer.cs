
using Microsoft.EntityFrameworkCore;
using PropertyManagement.Api.Models;

namespace PropertyManagement.Api.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        // Apply pending migrations before seeding.
        await context.Database.MigrateAsync();

        // Keep the complete seed operation atomic.
        await using var transaction =
            await context.Database.BeginTransactionAsync();

        try
        {
            if (!await context.Properties.AnyAsync())
            {
                var hasPartialData =
                    await context.Units.AnyAsync() ||
                    await context.Tenants.AnyAsync() ||
                    await context.Leases.AnyAsync() ||
                    await context.Technicians.AnyAsync() ||
                    await context.MaintenanceRequests.AnyAsync() ||
                    await context.Visits.AnyAsync();

                if (hasPartialData)
                {
                    throw new InvalidOperationException(
                        "The database contains partial seed data. " +
                        "Review the existing records before initializing it.");
                }

                await SeedReferenceDataAsync(context);
            }

            // Seed requests only when they do not exist.
            if (!await context.MaintenanceRequests.AnyAsync())
            {
                await SeedMaintenanceRequestsAsync(context);
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static async Task SeedReferenceDataAsync(AppDbContext context)
    {
        // 1. Properties: 3 buildings.
        var properties = new List<Property>
        {
            new()
            {
                Name = "Torre del Pacifico",
                Address = "Av. del Mar 1200",
                City = "Mazatlan",
                State = "Sinaloa",
                PostalCode = "82110"
            },
            new()
            {
                Name = "Residencial Las Palmas",
                Address = "Av. Camaron Sabalo 500",
                City = "Mazatlan",
                State = "Sinaloa",
                PostalCode = "82100"
            },
            new()
            {
                Name = "Condominios Marina",
                Address = "Av. Marina 300",
                City = "Mazatlan",
                State = "Sinaloa",
                PostalCode = "82103"
            }
        };

        context.Properties.AddRange(properties);
        await context.SaveChangesAsync();

        // 2. Units: 10 per property (30 total).
        var units = new List<Unit>();

        foreach (var property in properties)
        {
            for (int i = 1; i <= 10; i++)
            {
                units.Add(new Unit
                {
                    UnitNumber = $"{i:D3}",
                    // Two units per floor (floors 1-5); ground floor units are shops.
                    Floor = (i - 1) / 2 + 1,
                    Type = i <= 2 ? "Local" : "Departamento",
                    IsActive = true,
                    PropertyId = property.Id
                });
            }
        }

        // 3. Tenants: 20 total.
        var tenants = new List<Tenant>();

        for (int i = 1; i <= 20; i++)
        {
            tenants.Add(new Tenant
            {
                FirstName = $"Tenant{i}",
                LastName = $"Demo{i}",
                Email = $"tenant{i}@example.com",
                Phone = $"669000{i:D4}"
            });
        }

        // 4. Technicians: 5 total, including one inactive.
        var technicians = new List<Technician>
        {
            new()
            {
                FirstName = "Carlos",
                LastName = "Ramirez",
                Email = "carlos@demo.com",
                Specialty = "Plomería",
                IsActive = true
            },
            new()
            {
                FirstName = "Miguel",
                LastName = "Torres",
                Email = "miguel@demo.com",
                Specialty = "Electricidad",
                IsActive = true
            },
            new()
            {
                FirstName = "Jose",
                LastName = "Hernandez",
                Email = "jose@demo.com",
                Specialty = "General",
                IsActive = true
            },
            new()
            {
                FirstName = "Luis",
                LastName = "Gonzalez",
                Email = "luis@demo.com",
                Specialty = "Plomería",
                IsActive = true
            },
            new()
            {
                FirstName = "Pedro",
                LastName = "Martinez",
                Email = "pedro@demo.com",
                Specialty = "Electricidad",
                IsActive = false
            }
        };

        context.Units.AddRange(units);
        context.Tenants.AddRange(tenants);
        context.Technicians.AddRange(technicians);

        await context.SaveChangesAsync();

        // 5. Leases: 20 current and 4 historical.
        var today = DateTime.UtcNow.Date;
        var leases = new List<Lease>();

        for (int i = 0; i < tenants.Count; i++)
        {
            leases.Add(new Lease
            {
                StartDate = today.AddMonths(-12),
                EndDate = i == 0
                    ? (DateTime?)null
                    : today.AddMonths(12),
                MonthlyRent = 8500m + (i * 250m),
                UnitId = units[i].Id,
                TenantId = tenants[i].Id
            });
        }

        // Historical contracts ended before the current contracts started.
        for (int i = 0; i < 4; i++)
        {
            leases.Add(new Lease
            {
                StartDate = today.AddMonths(-30),
                EndDate = today.AddMonths(-13),
                MonthlyRent = 7500m + (i * 250m),
                UnitId = units[i].Id,
                TenantId = tenants[i].Id
            });
        }

        context.Leases.AddRange(leases);
        await context.SaveChangesAsync();
    }

    private static async Task SeedMaintenanceRequestsAsync(
        AppDbContext context)
    {
        var today = DateTime.UtcNow.Date;

        // Only use leases that are actually current according to their dates.
        var activeLeases = await context.Leases
            .Where(l =>
                l.StartDate <= today &&
                (l.EndDate == null || l.EndDate >= today))
            .OrderBy(l => l.Id)
            .ToListAsync();

        var activeTechnicians = await context.Technicians
            .Where(t => t.IsActive)
            .OrderBy(t => t.Id)
            .ToListAsync();

        if (activeLeases.Count == 0)
        {
            throw new InvalidOperationException(
                "Cannot seed maintenance requests without current leases.");
        }

        if (activeTechnicians.Count == 0)
        {
            throw new InvalidOperationException(
                "Cannot seed assigned requests without active technicians.");
        }

        var statuses = new[]
        {
            "Abierta",
            "Asignada",
            "EnProgreso",
            "Cerrada",
            "Cancelada"
        };

        var priorities = new[]
        {
            "Baja",
            "Media",
            "Alta",
            "Urgente"
        };

        var categories = new[]
        {
            "Plomería",
            "Electricidad",
            "General"
        };

        var now = DateTime.UtcNow;
        var sixMonthsAgo = now.Date.AddMonths(-6);
        var daysInRange = (int)(now.Date - sixMonthsAgo).TotalDays;

        // 6. Maintenance requests: 100 total, 20 per status.
        var requests = new List<MaintenanceRequest>();

        for (int i = 0; i < 100; i++)
        {
            var status = statuses[i % statuses.Length];

            // Each lease receives requests in all five statuses.
            var lease = activeLeases[
                (i / statuses.Length) % activeLeases.Count];

            // Distribute creation dates across the last six months.
            var daysAgo = 1 +
                (i * Math.Max(daysInRange - 1, 0) / 99);

            var createdAt = now.AddDays(-daysAgo);

            var requiresTechnician =
                status is "Asignada" or "EnProgreso" or "Cerrada";

            var category = categories[i % categories.Length];

            // Prefer technicians whose specialty matches the category
            // (General technicians can attend any category).
            var candidates = activeTechnicians
                .Where(t =>
                    category == "General" ||
                    t.Specialty == category ||
                    t.Specialty == "General")
                .ToList();

            if (candidates.Count == 0)
            {
                candidates = activeTechnicians;
            }

            var technician = requiresTechnician
                ? candidates[i % candidates.Count]
                : null;

            requests.Add(new MaintenanceRequest
            {
                Title = $"Solicitud de mantenimiento {i + 1}",
                Description =
                    $"Descripcion de prueba para la solicitud {i + 1}.",
                Status = status,
                Priority = priorities[i % priorities.Length],
                Category = category,
                CreatedAt = createdAt,
                ClosedAt = status == "Cerrada"
                    ? createdAt.AddHours(4)
                    : null,
                UnitId = lease.UnitId,
                TenantId = lease.TenantId,
                TechnicianId = technician?.Id
            });
        }

        context.MaintenanceRequests.AddRange(requests);
        await context.SaveChangesAsync();

        // 7. Every closed request receives at least one visit.
        var visits = requests
            .Where(r => r.Status == "Cerrada")
            .Select(r => new Visit
            {
                VisitDate = r.CreatedAt.AddHours(2),
                Description =
                    "Visita de mantenimiento para completar la solicitud.",
                Cost = 500m,
                MaintenanceRequestId = r.Id,
                TechnicianId = r.TechnicianId!.Value
            })
            .ToList();

        context.Visits.AddRange(visits);
        await context.SaveChangesAsync();
    }
}
