using PasajeYa.Domain.Entities;
using PasajeYa.Domain.Enums;

namespace PasajeYa.Domain.Tests.Entities;

public class ViajeTests
{
    private readonly DateTime _ahora = new(2026, 10, 9, 15, 0, 0);

    [Fact]
    public void AsientosDisponibles_SinBoletos_DevuelveCapacidad()
    {
        // Arrange
        var viaje = new Viaje { Bus = new Bus { Placa = "BDS275", Capacidad = 32 } };

        // Act
        var resultado = viaje.AsientosDisponibles(_ahora);

        // Assert
        Assert.Equal(32, resultado);
        Assert.Fail("Prueba rota a propósito");
    }

    [Fact]
    public void AsientosDisponibles_ConBoletosPagados_RestaUnAsiento()
    {
        // Arrange
        var viaje = new Viaje { Bus = new Bus { Placa = "BDS275", Capacidad = 32 } };
        viaje.Boletos.Add(new Boleto { Estado = EstadoBoleto.Pagado });

        // Act
        var resultado = viaje.AsientosDisponibles(_ahora);

        // Assert
        Assert.Equal(31, resultado);
    }

    [Fact]
    public void AsientosDisponibles_ConBoletosReservados_RestaUnAsiento()
    {
        // Arrange
        var viaje = new Viaje { Bus = new Bus { Placa = "BDS275", Capacidad = 32 } };
        viaje.Boletos.Add(new Boleto { Estado = EstadoBoleto.Reservado, ReservadoHasta = _ahora.AddMinutes(10) });

        // Act
        var resultado = viaje.AsientosDisponibles(_ahora);

        // Assert
        Assert.Equal(31, resultado);
    }

    [Fact]
    public void AsientosDisponibles_ConBoletosAnulados_DevuelveCapacidad()
    {
        // Arrange
        var viaje = new Viaje { Bus = new Bus { Placa = "BDS275", Capacidad = 32 } };
        viaje.Boletos.Add(new Boleto { Estado = EstadoBoleto.Anulado });

        // Act
        var resultado = viaje.AsientosDisponibles(_ahora);

        // Assert
        Assert.Equal(32, resultado);
    }

    [Fact]
    public void AsientosDisponibles_ConTodosBoletosPagados_DevuelveCero()
    {
        // Arrange
        var viaje = new Viaje
        {
            Bus = new Bus { Placa = "BDS275", Capacidad = 2 },
            Boletos = [
                new Boleto { Estado = EstadoBoleto.Pagado},
                new Boleto { Estado = EstadoBoleto.Pagado}
            ]
        };

        // Act
        var resultado = viaje.AsientosDisponibles(_ahora);

        // Assert
        Assert.Equal(0, resultado);
    }

    [Fact]
    public void AsientoOcupado_ConUnBoletoPagado_DevuelveTrue()
    {
        // Arrange
        var viaje = new Viaje
        {
            Boletos = [
                new Boleto { NumeroAsiento = 1, Estado = EstadoBoleto.Pagado }
            ]
        };

        // Act
        var resultado = viaje.AsientoOcupado(1, _ahora);

        // Assert
        Assert.True(resultado);
    }

    [Fact]
    public void AsientoOcupado_ConUnBoletoAnulado_DevuelveFalse()
    {
        // Arrange
        var viaje = new Viaje
        {
            Boletos = [
                new Boleto { NumeroAsiento = 1, Estado = EstadoBoleto.Anulado }
            ]
        };

        // Act
        var resultado = viaje.AsientoOcupado(1, _ahora);

        // Assert
        Assert.False(resultado);
    }

    [Fact]
    public void AsientoOcupado_SinBoletos_DevuelveFalse()
    {
        // Arrange
        var viaje = new Viaje();

        // Act
        var resultado = viaje.AsientoOcupado(1, _ahora);

        // Assert
        Assert.False(resultado);
    }

    [Fact]
    public void AsientoOcupado_ConReservaVencida_DevuelveFalse()
    {
        // Arrange
        var viaje = new Viaje
        {
            Boletos = [
                new Boleto { NumeroAsiento = 1, Estado = EstadoBoleto.Reservado, ReservadoHasta = _ahora.AddMinutes(-1) }
            ]
        };

        // Act
        var resultado = viaje.AsientoOcupado(1, _ahora);

        // Assert   
        Assert.False(resultado);
    }

    [Fact]
    public void AsientoOcupado_ConReservaVigente_DevuelveTrue()
    {
        // Arrange
        var viaje = new Viaje
        {
            Boletos = [
                new Boleto { NumeroAsiento = 1, Estado = EstadoBoleto.Reservado, ReservadoHasta = _ahora.AddMinutes(10) }
            ]
        };

        // Act
        var resultado = viaje.AsientoOcupado(1, _ahora);

        // Assert   
        Assert.True(resultado);
    }
}