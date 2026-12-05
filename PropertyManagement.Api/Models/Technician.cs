namespace PropertyManagement.Api.Models;

public class Technician
{
    public int Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    // Plomería | Electricidad | General
    public string Specialty { get; set; } = "General";

    public bool IsActive { get; set; } = true;

    public ICollection<MaintenanceRequest> AssignedRequests { get; set; }
        = new List<MaintenanceRequest>();

    public ICollection<Visit> Visits { get; set; }
        = new List<Visit>();
}