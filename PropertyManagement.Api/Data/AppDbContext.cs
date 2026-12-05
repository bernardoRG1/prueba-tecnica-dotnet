using Microsoft.EntityFrameworkCore;
using PropertyManagement.Api.Models;

namespace PropertyManagement.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<Visit> Visits => Set<Visit>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Todas las fechas se guardan en UTC; al leerlas se marcan como UTC para que el JSON lleve la Z.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcNullableDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Property>(entity =>
        {
            entity.Property(p => p.Name).HasMaxLength(150).IsRequired();
            entity.Property(p => p.Address).HasMaxLength(250).IsRequired();
            entity.Property(p => p.City).HasMaxLength(100).IsRequired();
            entity.Property(p => p.State).HasMaxLength(100).IsRequired();
            entity.Property(p => p.PostalCode).HasMaxLength(10).IsRequired();
        });

        modelBuilder.Entity<Unit>(entity =>
        {
            entity.Property(u => u.UnitNumber).HasMaxLength(20).IsRequired();

            entity.Property(u => u.Type)
                .HasMaxLength(20)
                .HasDefaultValue("Departamento")
                .IsRequired();

            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Units_Type",
                    "[Type] IN (N'Departamento', N'Local')");

                table.HasCheckConstraint(
                    "CK_Units_Floor",
                    "[Floor] >= 0");
            });

            entity.HasIndex(u => new { u.PropertyId, u.UnitNumber })
                .IsUnique();

            entity.HasOne(u => u.Property)
                .WithMany(p => p.Units)
                .HasForeignKey(u => u.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.Property(t => t.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(t => t.LastName).HasMaxLength(100).IsRequired();
            entity.Property(t => t.Email).HasMaxLength(150).IsRequired();
            entity.Property(t => t.Phone).HasMaxLength(20).IsRequired();

            entity.HasIndex(t => t.Email).IsUnique();
        });

        modelBuilder.Entity<Lease>(entity =>
        {
            entity.Property(l => l.MonthlyRent).HasPrecision(12, 2);

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Leases_Dates",
                    "[EndDate] > [StartDate]"));

            // Un contrato es vigente por fechas; el traslape se valida en el servicio porque no se puede expresar con un índice.
            entity.HasIndex(l => new { l.UnitId, l.StartDate, l.EndDate });

            entity.HasIndex(l => new { l.TenantId, l.StartDate });

            entity.HasOne(l => l.Unit)
                .WithMany(u => u.Leases)
                .HasForeignKey(l => l.UnitId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Tenant)
                .WithMany(t => t.Leases)
                .HasForeignKey(l => l.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Technician>(entity =>
        {
            entity.Property(t => t.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(t => t.LastName).HasMaxLength(100).IsRequired();
            entity.Property(t => t.Email).HasMaxLength(150).IsRequired();

            entity.Property(t => t.Specialty)
                .HasMaxLength(20)
                .HasDefaultValue("General")
                .IsRequired();

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Technicians_Specialty",
                    "[Specialty] IN (N'Plomería', N'Electricidad', N'General')"));

            entity.HasIndex(t => t.Email).IsUnique();
        });

        modelBuilder.Entity<MaintenanceRequest>(entity =>
        {
            entity.Property(r => r.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(r => r.Description)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(r => r.Status)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(r => r.Priority)
                .HasMaxLength(20)
                .HasDefaultValue("Media")
                .IsRequired();

            entity.Property(r => r.Category)
                .HasMaxLength(20)
                .HasDefaultValue("General")
                .IsRequired();

            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_MaintenanceRequests_Status",
                    "[Status] IN ('Abierta', 'Asignada', 'EnProgreso', 'Cerrada', 'Cancelada')");

                table.HasCheckConstraint(
                    "CK_MaintenanceRequests_Priority",
                    "[Priority] IN ('Baja', 'Media', 'Alta', 'Urgente')");

                table.HasCheckConstraint(
                    "CK_MaintenanceRequests_Category",
                    "[Category] IN (N'Plomería', N'Electricidad', N'General')");

                table.HasCheckConstraint(
                    "CK_MaintenanceRequests_ClosedAt",
                    "([Status] = 'Cerrada' AND [ClosedAt] IS NOT NULL) OR ([Status] <> 'Cerrada' AND [ClosedAt] IS NULL)");
            });

            // Para el listado y el resumen por edificio, que filtran por fecha de creación.
            entity.HasIndex(r => r.CreatedAt)
                .IncludeProperties(r => new { r.Status, r.UnitId, r.ClosedAt });

            entity.HasIndex(r => new { r.TechnicianId, r.Status });

            entity.HasOne(r => r.Unit)
                .WithMany(u => u.MaintenanceRequests)
                .HasForeignKey(r => r.UnitId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Tenant)
                .WithMany()
                .HasForeignKey(r => r.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Technician)
                .WithMany(t => t.AssignedRequests)
                .HasForeignKey(r => r.TechnicianId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Visit>(entity =>
        {
            entity.Property(v => v.Description).HasMaxLength(1000).IsRequired();
            entity.Property(v => v.Cost).HasPrecision(12, 2);

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Visits_Cost",
                    "[Cost] >= 0"));

            entity.HasIndex(v => new { v.TechnicianId, v.VisitDate })
                .IncludeProperties(v => v.Cost);

            entity.HasOne(v => v.MaintenanceRequest)
                .WithMany(r => r.Visits)
                .HasForeignKey(v => v.MaintenanceRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.Technician)
                .WithMany(t => t.Visits)
                .HasForeignKey(v => v.TechnicianId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}