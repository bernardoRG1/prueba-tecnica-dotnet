using System.ComponentModel.DataAnnotations;
using PropertyManagement.Api.Domain;

namespace PropertyManagement.Api.Contracts.Queries;

public sealed class MaintenanceRequestFilter : IValidatableObject
{
    [AllowedValues(
        null,
        RequestStatus.Abierta,
        RequestStatus.Asignada,
        RequestStatus.EnProgreso,
        RequestStatus.Cerrada,
        RequestStatus.Cancelada,
        ErrorMessage = "Status debe ser Abierta, Asignada, EnProgreso, Cerrada o Cancelada.")]
    public string? Status { get; set; }

    [AllowedValues(null, "Baja", "Media", "Alta", "Urgente",
        ErrorMessage = "Priority debe ser Baja, Media, Alta o Urgente.")]
    public string? Priority { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "PropertyId debe ser mayor a 0.")]
    public int? PropertyId { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Page debe ser mayor a 0.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize debe estar entre 1 y 100.")]
    public int PageSize { get; set; } = 20;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From.HasValue && To.HasValue && From > To)
        {
            yield return new ValidationResult(
                "From no puede ser mayor que To.",
                [nameof(From), nameof(To)]);
        }
    }
}
