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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Property
        modelBuilder.Entity<Property>(entity =>
        {
            entity.Property(p => p.Name).HasMaxLength(150).IsRequired();
            entity.Property(p => p.Address).HasMaxLength(250).IsRequired();
            entity.Property(p => p.City).HasMaxLength(100).IsRequired();
            entity.Property(p => p.State).HasMaxLength(100).IsRequired();
            entity.Property(p => p.PostalCode).HasMaxLength(10).IsRequired();
        });

        // Unit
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

        // Tenant
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.Property(t => t.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(t => t.LastName).HasMaxLength(100).IsRequired();
            entity.Property(t => t.Email).HasMaxLength(150).IsRequired();
            entity.Property(t => t.Phone).HasMaxLength(20).IsRequired();

            entity.HasIndex(t => t.Email).IsUnique();
        });

        // Lease
        modelBuilder.Entity<Lease>(entity =>
        {
            entity.Property(l => l.MonthlyRent).HasPrecision(12, 2);

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Leases_Dates",
                    "[EndDate] > [StartDate]"));

            // A lease is current by its dates (StartDate <= today and EndDate null or >= today).
            // Overlapping current leases per unit are rejected in the application layer,
            // because a date-overlap rule cannot be expressed with a unique index.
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

        // Technician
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

        // MaintenanceRequest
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
        // Visit
        modelBuilder.Entity<Visit>(entity =>
        {
            entity.Property(v => v.Description).HasMaxLength(1000).IsRequired();
            entity.Property(v => v.Cost).HasPrecision(12, 2);

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Visits_Cost",
                    "[Cost] >= 0"));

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