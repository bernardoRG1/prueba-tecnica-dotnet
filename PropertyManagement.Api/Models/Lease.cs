namespace PropertyManagement.Api.Models;

public class Lease
{
    public int Id { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }
    
    public decimal MonthlyRent { get; set; }

    public bool IsActive { get; set; } = true;

    public int UnitId { get; set; }

    public Unit Unit { get; set; } = null!;

    public int TenantId { get; set; }

    public Tenant Tenant { get; set; } = null!;
}