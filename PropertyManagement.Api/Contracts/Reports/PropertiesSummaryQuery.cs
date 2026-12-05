using System.ComponentModel.DataAnnotations;

namespace PropertyManagement.Api.Contracts.Reports;

public sealed class PropertiesSummaryQuery : IValidatableObject
{
    [Required(ErrorMessage = "From es obligatorio.")]
    public DateTime? From { get; set; }

    [Required(ErrorMessage = "To es obligatorio.")]
    public DateTime? To { get; set; }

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
