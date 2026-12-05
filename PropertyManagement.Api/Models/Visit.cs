namespace PropertyManagement.Api.Models;

public class Visit
{
    public int Id { get; set; }

    public DateTime VisitDate { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Cost { get; set; }

    public int MaintenanceRequestId { get; set; }

    public MaintenanceRequest MaintenanceRequest { get; set; } = null!;

    public int TechnicianId { get; set; }

    public Technician Technician { get; set; } = null!;
}