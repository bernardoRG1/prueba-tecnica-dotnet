    namespace PropertyManagement.Api.Models;

public class Tenant
{
    public int Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public ICollection<Lease> Leases { get; set; } = new List<Lease>();
}