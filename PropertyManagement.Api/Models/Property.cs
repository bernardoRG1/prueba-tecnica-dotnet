namespace PropertyManagement.Api.Models;

public class Property
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string PostalCode { get; set; } = string.Empty;

    public ICollection<Unit> Units { get; set; } = new List<Unit>();
}