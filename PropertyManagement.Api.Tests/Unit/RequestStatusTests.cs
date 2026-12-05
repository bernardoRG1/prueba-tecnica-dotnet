using PropertyManagement.Api.Domain;

namespace PropertyManagement.Api.Tests.Unit;

public class RequestStatusTests
{
    [Theory]
    [InlineData(RequestStatus.Abierta, RequestStatus.Asignada)]
    [InlineData(RequestStatus.Abierta, RequestStatus.Cancelada)]
    [InlineData(RequestStatus.Asignada, RequestStatus.EnProgreso)]
    [InlineData(RequestStatus.Asignada, RequestStatus.Cancelada)]
    [InlineData(RequestStatus.EnProgreso, RequestStatus.Cerrada)]
    public void CanTransition_TransicionPermitida_DevuelveTrue(string from, string to)
    {
        Assert.True(RequestStatus.CanTransition(from, to));
    }

    [Theory]
    [InlineData(RequestStatus.Abierta, RequestStatus.EnProgreso)]
    [InlineData(RequestStatus.Abierta, RequestStatus.Cerrada)]
    [InlineData(RequestStatus.Asignada, RequestStatus.Cerrada)]
    [InlineData(RequestStatus.Asignada, RequestStatus.Abierta)]
    [InlineData(RequestStatus.EnProgreso, RequestStatus.Cancelada)]
    [InlineData(RequestStatus.EnProgreso, RequestStatus.Asignada)]
    [InlineData(RequestStatus.Cerrada, RequestStatus.Abierta)]
    [InlineData(RequestStatus.Cerrada, RequestStatus.Cancelada)]
    [InlineData(RequestStatus.Cancelada, RequestStatus.Abierta)]
    [InlineData(RequestStatus.Abierta, RequestStatus.Abierta)]
    public void CanTransition_TransicionNoPermitida_DevuelveFalse(string from, string to)
    {
        Assert.False(RequestStatus.CanTransition(from, to));
    }

    [Fact]
    public void CanTransition_EstadoDesconocido_DevuelveFalse()
    {
        Assert.False(RequestStatus.CanTransition("Pausada", RequestStatus.Abierta));
    }
}
