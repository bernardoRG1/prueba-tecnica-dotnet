using System.ComponentModel.DataAnnotations;
using PropertyManagement.Api.Domain;

namespace PropertyManagement.Api.Contracts;

public sealed class UpdateStatusRequest : IValidatableObject
{
    [Required(ErrorMessage = "El estado es obligatorio.")]
    [AllowedValues(
        RequestStatus.Abierta,
        RequestStatus.Asignada,
        RequestStatus.EnProgreso,
        RequestStatus.Cerrada,
        RequestStatus.Cancelada,
        ErrorMessage = "Status debe ser Abierta, Asignada, EnProgreso, Cerrada o Cancelada.")]
    public string Status { get; set; } = string.Empty;

    public int? TechnicianId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status == RequestStatus.Asignada && TechnicianId is null or <= 0)
        {
            yield return new ValidationResult(
                "Para asignar la solicitud se necesita TechnicianId.",
                [nameof(TechnicianId)]);
        }
    }
}
