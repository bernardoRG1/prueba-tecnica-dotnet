using System.ComponentModel.DataAnnotations;
using PropertyManagement.Api.Contracts;
using PropertyManagement.Api.Domain;

namespace PropertyManagement.Api.Tests.Unit;

public class ContractValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void UpdateStatus_AsignarSinTecnico_EsInvalido()
    {
        var request = new UpdateStatusRequest { Status = RequestStatus.Asignada };

        var errors = Validate(request);

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(UpdateStatusRequest.TechnicianId)));
    }

    [Fact]
    public void UpdateStatus_AsignarConTecnico_EsValido()
    {
        var request = new UpdateStatusRequest { Status = RequestStatus.Asignada, TechnicianId = 1 };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void UpdateStatus_EstadoInexistente_EsInvalido()
    {
        var request = new UpdateStatusRequest { Status = "Pausada" };

        Assert.NotEmpty(Validate(request));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void Visita_CostoNegativo_EsInvalido(double cost)
    {
        var request = new CreateVisitRequest { TechnicianId = 1, Notes = "Revision", Cost = (decimal)cost };

        Assert.Contains(Validate(request), e => e.MemberNames.Contains(nameof(CreateVisitRequest.Cost)));
    }

    [Fact]
    public void Visita_SinCosto_EsInvalido()
    {
        var request = new CreateVisitRequest { TechnicianId = 1, Notes = "Revision" };

        Assert.Contains(Validate(request), e => e.MemberNames.Contains(nameof(CreateVisitRequest.Cost)));
    }

    [Fact]
    public void Visita_CostoCero_EsValido()
    {
        var request = new CreateVisitRequest { TechnicianId = 1, Notes = "Revision", Cost = 0 };

        Assert.Empty(Validate(request));
    }
}
