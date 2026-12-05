namespace PropertyManagement.Api.Models;

public class MaintenanceRequest
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = "Abierta";

    public string Priority { get; set; } = "Media";

    public string Category { get; set; } = "General";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ClosedAt { get; set; }

    public int UnitId { get; set; }

    public Unit Unit { get; set; } = null!;

    public int TenantId { get; set; }

    public Tenant Tenant { get; set; } = null!;

    public int? TechnicianId { get; set; }

    public Technician? Technician { get; set; }

    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}