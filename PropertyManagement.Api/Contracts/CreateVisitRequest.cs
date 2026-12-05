using System.ComponentModel.DataAnnotations;

namespace PropertyManagement.Api.Contracts;

public sealed class CreateVisitRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "TechnicianId es obligatorio.")]
    public int TechnicianId { get; set; }

    public DateTime? VisitDate { get; set; }

    [Required(ErrorMessage = "Las notas son obligatorias.")]
    [StringLength(1000, MinimumLength = 3)]
    public string Notes { get; set; } = string.Empty;

    // Regla 6.
    [Required(ErrorMessage = "El costo es obligatorio.")]
    [Range(typeof(decimal), "0", "9999999999.99",
        ErrorMessage = "El costo no puede ser negativo.")]
    public decimal? Cost { get; set; }
}
