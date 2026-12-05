namespace PropertyManagement.Api.Models;

public class Unit
{
    public int Id { get; set; }

    public string UnitNumber { get; set; } = string.Empty;

    public int Floor { get; set; }

    public string Type { get; set; } = "Departamento";

    public bool IsActive { get; set; } = true;

    public int PropertyId { get; set; }

    public Property Property { get; set; } = null!;

    public ICollection<Lease> Leases { get; set; } = new List<Lease>();

    public ICollection<MaintenanceRequest> MaintenanceRequests { get; set; }
        = new List<MaintenanceRequest>();
}