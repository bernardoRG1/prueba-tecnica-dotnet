using System.ComponentModel.DataAnnotations;

namespace PropertyManagement.Api.Contracts;

public sealed class CreateMaintenanceRequestRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "UnitId es obligatorio.")]
    public int UnitId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "TenantId es obligatorio.")]
    public int TenantId { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(2000, MinimumLength = 5)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [AllowedValues("Plomería", "Electricidad", "General",
        ErrorMessage = "Category debe ser Plomería, Electricidad o General.")]
    public string Category { get; set; } = "General";

    [Required]
    [AllowedValues("Baja", "Media", "Alta", "Urgente",
        ErrorMessage = "Priority debe ser Baja, Media, Alta o Urgente.")]
    public string Priority { get; set; } = "Media";
}