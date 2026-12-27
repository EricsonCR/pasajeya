using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using PasajeYa.Application.Dtos;
using PasajeYa.Application.Exceptions;
using PasajeYa.Application.Interfaces;
using PasajeYa.Application.Services;
using PasajeYa.Domain.Entities;
using PasajeYa.Domain.Enums;

namespace PasajeYa.Application.Tests.Services;

public class BoletoServiceTests
{
    private static readonly Guid CodigoBoleto = Guid.NewGuid();
    private readonly BoletoService _boletoService;
    private readonly IViajeRepository _viajeRepository = Substitute.For<IViajeRepository>();
    private readonly IBoletoRepository _boletoRepository = Substitute.For<IBoletoRepository>();
    private readonly IPasarelaPago _pasarelaPago = Substitute.For<IPasarelaPago>();
    private readonly FakeTimeProvider _reloj = new(new DateTimeOffset(2026, 10, 28, 9, 15, 0, TimeSpan.Zero));
    private readonly ReservarBoletoRequest _requestValido = new(1, 1, "46348500", "Ericson", "Cruz", "ericson@gmail.com", "987654321");
    private readonly PagarBoletoRequest _pagoValido = new("tok_123", "master", 1, "comprador@testuser.com", "clave-1");
    private DateTime Ahora => _reloj.GetLocalNow().DateTime;

    public BoletoServiceTests()
    {
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns((Viaje?)null);
        _boletoRepository.ApartarParaPagoAsync(Arg.Any<int>(), Arg.Any<DateTime>()).Returns(true);
        _boletoService = new BoletoService(_boletoRepository, _viajeRepository, _reloj, _pasarelaPago);
    }

    [Fact]
    public async Task ReservarAsync_DniInvalido_LanzaErrorEnDni()
    {
        // Arrange
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddDays(1),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 }
        };
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);
        var request = _requestValido with { Dni = "4634850" };

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.ReservarAsync(request));

        // Assert
        Assert.True(ex.Errores.ContainsKey("dni"));
    }

    [Fact]
    public async Task ReservarAsync_CorreoInvalido_LanzaErrorEnCorreo()
    {
        // Arrange
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddDays(1),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 }
        };
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);
        var request = _requestValido with { Correo = "ericson_gmail.com" };

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.ReservarAsync(request));

        // Assert
        Assert.True(ex.Errores.ContainsKey("correo"));
    }

    [Fact]
    public async Task ReservarAsync_ViajeNoExiste_LanzaNoEncontrado()
    {
        // Arrange
        var request = _requestValido with { ViajeId = 0 };

        // Act
        var ex = await Assert.ThrowsAsync<NoEncontradoException>(() => _boletoService.ReservarAsync(request));

        // Assert
        Assert.Equal($"El viaje {request.ViajeId} no existe", ex.Message);
    }

    [Fact]
    public async Task ReservarAsync_AsientoFueraDeRango_LanzaErrorEnNumeroAsiento()
    {
        // Arrange
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddDays(1),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 }
        };
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);
        var request = _requestValido with { NumeroAsiento = 0 };

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.ReservarAsync(request));

        // Assert
        Assert.True(ex.Errores.ContainsKey("numeroAsiento"));
    }

    [Fact]
    public async Task ReservarAsync_AsientoOcupado_LanzaConflicto()
    {
        // Arrange
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddDays(1),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 },
            Boletos = [
                new Boleto { NumeroAsiento = 1, Estado = EstadoBoleto.Reservado, ReservadoHasta = _reloj.GetLocalNow().DateTime.AddMinutes(15) }
            ]
        };
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => _boletoService.ReservarAsync(_requestValido));

        // Assert
        Assert.Equal($"El número asiento {_requestValido.NumeroAsiento} ya está ocupado", ex.Message);
    }

    [Fact]
    public async Task ReservarAsync_DatosValidos_DevuelveBoletoReservado()
    {
        // Arrange
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddDays(1),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 },
        };
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);

        // Act
        var resultado = await _boletoService.ReservarAsync(_requestValido);

        // Assert
        Assert.Equal(1, resultado.ViajeId);
        Assert.Equal(1, resultado.NumeroAsiento);
        Assert.Equal(EstadoBoleto.Reservado, resultado.Estado);
        Assert.Equal(_reloj.GetLocalNow().DateTime.AddMinutes(15), resultado.ReservadoHasta);
    }

    [Fact]
    public async Task ReservarAsync_DosReservas_DevuelvenCodigosDistintos()
    {
        // Arrange
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddDays(1),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 }
        };
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);

        // Act
        var primera = await _boletoService.ReservarAsync(_requestValido);
        var segunda = await _boletoService.ReservarAsync(_requestValido with { NumeroAsiento = 2 });

        // Assert
        Assert.NotEqual(Guid.Empty, primera.Codigo);
        Assert.NotEqual(primera.Codigo, segunda.Codigo);
    }

    [Fact]
    public async Task ReservarAsync_ConReservaVencida_EnviaVencidoAlRepositorio()
    {
        // Arrange
        var boletoVencido = new Boleto { NumeroAsiento = 1, Estado = EstadoBoleto.Reservado, ReservadoHasta = _reloj.GetLocalNow().DateTime.AddMinutes(-1) };
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddDays(1),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 },
            Boletos = [boletoVencido]
        };

        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);

        // Act
        await _boletoService.ReservarAsync(_requestValido);

        // Assert
        await _boletoRepository.Received(1).ReservarAsync(Arg.Any<Boleto>(), boletoVencido);
    }

    [Theory]
    [InlineData(-60)] // salió hace 1 hora
    [InlineData(0)]   // sale justo ahora
    public async Task ReservarAsync_ViajeYaSalio_LanzaErrorEnViajeId(int minutosDesdeAhora)
    {
        // Arrange
        var viaje = new Viaje
        {
            Id = 1,
            Salida = Ahora.AddMinutes(minutosDesdeAhora),
            Bus = new Bus { Placa = "BDS275", Capacidad = 32 }
        };
        _viajeRepository.ObtenerPorIdAsync(Arg.Any<int>()).Returns(viaje);

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.ReservarAsync(_requestValido));

        // Assert
        Assert.Equal(["El viaje ya salió, no se puede reservar."], ex.Errores["viajeId"]);
        await _boletoRepository.DidNotReceive().ReservarAsync(Arg.Any<Boleto>(), Arg.Any<Boleto?>());
    }

    [Fact]
    public async Task ObtenerAsync_BoletoNoExiste_LanzaNoEncontrado()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(Arg.Any<Guid>()).Returns((Boleto?)null);

        // Act
        var ex = await Assert.ThrowsAsync<NoEncontradoException>(() => _boletoService.ObtenerAsync(Guid.NewGuid()));

        // Assert
        Assert.Equal("El boleto no existe", ex.Message);
    }

    [Fact]
    public async Task ObtenerAsync_BoletoExiste_DevuelveDetalleConDatosDelViaje()
    {
        // Arrange
        var boleto = new Boleto
        {
            Id = 120,
            Codigo = CodigoBoleto,
            ViajeId = 3,
            NumeroAsiento = 5,
            Estado = EstadoBoleto.Reservado,
            Dni = "46348500",
            Nombres = "Ericson",
            Apellidos = "Cruz",
            ReservadoHasta = Ahora.AddMinutes(15),
            Viaje = new Viaje
            {
                Salida = Ahora.AddDays(1),
                Precio = 69.90m,
                Ruta = new Ruta
                {
                    Origen = new Ciudad { Nombre = "Lima" },
                    Destino = new Ciudad { Nombre = "Arequipa" }
                }
            }
        };
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(boleto);

        // Act
        var detalle = await _boletoService.ObtenerAsync(CodigoBoleto);

        // Assert
        Assert.Equal(CodigoBoleto, detalle.Codigo);
        Assert.Equal(3, detalle.ViajeId);
        Assert.Equal(EstadoBoleto.Reservado, detalle.Estado);
        Assert.Equal("Lima", detalle.Origen);
        Assert.Equal("Arequipa", detalle.Destino);
        Assert.Equal(Ahora.AddDays(1), detalle.Salida);
        Assert.Equal(5, detalle.NumeroAsiento);
        Assert.Equal(69.90m, detalle.Precio);
        Assert.Equal("46348500", detalle.Dni);
        Assert.Equal(Ahora.AddMinutes(15), detalle.ReservadoHasta);
        Assert.Null(detalle.NumeroOperacion);
        Assert.Null(detalle.FechaPago);
    }

    // ===== ObtenerAsync con pagos (HU-05) =====

    [Fact]
    public async Task ObtenerAsync_ConPagoRechazadoYAprobado_DevuelveDatosDelAprobado()
    {
        // Arrange
        var boleto = BoletoReservado();
        boleto.Estado = EstadoBoleto.Pagado;
        boleto.Viaje!.Ruta = new Ruta
        {
            Origen = new Ciudad { Nombre = "Lima" },
            Destino = new Ciudad { Nombre = "Arequipa" }
        };
        boleto.Pagos =
        [
            new Pago { Estado = EstadoPago.Rechazado, NumeroOperacion = "PAY01-RECHAZADO", Fecha = Ahora.AddMinutes(-5) },
            new Pago { Estado = EstadoPago.Aprobado, NumeroOperacion = "PAY01-APROBADO", Fecha = Ahora }
        ];
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(boleto);

        // Act
        var detalle = await _boletoService.ObtenerAsync(CodigoBoleto);

        // Assert
        Assert.Equal(EstadoBoleto.Pagado, detalle.Estado);
        Assert.Equal("PAY01-APROBADO", detalle.NumeroOperacion);
        Assert.Equal(Ahora, detalle.FechaPago);
    }

    // ===== PagarAsync (HU-04) =====

    private Boleto BoletoReservado() => new()
    {
        Id = 120,
        Codigo = CodigoBoleto,
        NumeroAsiento = 5,
        Estado = EstadoBoleto.Reservado,
        ReservadoHasta = Ahora.AddMinutes(10),
        Viaje = new Viaje { Salida = Ahora.AddDays(1), Precio = 69.90m }
    };

    [Fact]
    public async Task PagarAsync_TokenVacio_LanzaErrorEnToken()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(BoletoReservado());
        var request = _pagoValido with { Token = "" };

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.PagarAsync(CodigoBoleto, request));

        // Assert
        Assert.True(ex.Errores.ContainsKey("token"));
    }

    [Fact]
    public async Task PagarAsync_CuotasCero_LanzaErrorEnCuotas()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(BoletoReservado());
        var request = _pagoValido with { Cuotas = 0 };

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.PagarAsync(CodigoBoleto, request));

        // Assert
        Assert.True(ex.Errores.ContainsKey("cuotas"));
    }

    [Fact]
    public async Task PagarAsync_CorreoInvalido_LanzaErrorEnCorreoPagador()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(BoletoReservado());
        var request = _pagoValido with { CorreoPagador = "juan" };

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.PagarAsync(CodigoBoleto, request));

        // Assert
        Assert.Equal("El correo del pagador no es válido.", ex.Errores["correoPagador"][0]);
        await _pasarelaPago.DidNotReceive().CobrarAsync(Arg.Any<SolicitudCobro>());
    }

    [Fact]
    public async Task PagarAsync_BoletoNoExiste_LanzaNoEncontrado()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(Arg.Any<Guid>()).Returns((Boleto?)null);

        // Act
        var ex = await Assert.ThrowsAsync<NoEncontradoException>(() => _boletoService.PagarAsync(Guid.NewGuid(), _pagoValido));

        // Assert
        Assert.Equal("El boleto no existe", ex.Message);
        await _pasarelaPago.DidNotReceive().CobrarAsync(Arg.Any<SolicitudCobro>());
    }

    [Fact]
    public async Task PagarAsync_DatosValidos_CobraElPrecioDelViajeConElBoletoYLaClaveDelFront()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(BoletoReservado());
        _pasarelaPago.CobrarAsync(Arg.Any<SolicitudCobro>()).Returns(new ResultadoCobro(true, "PAY01"));

        // Act
        await _boletoService.PagarAsync(CodigoBoleto, _pagoValido);

        // Assert
        await _pasarelaPago.Received(1).CobrarAsync(Arg.Is<SolicitudCobro>(s =>
            s.BoletoId == 120 && s.Monto == 69.90m && s.Token == "tok_123" && s.ClaveIdempotencia == "clave-1"));
    }

    [Fact]
    public async Task PagarAsync_PagoAprobado_RegistraPagoYDevuelvePagado()
    {
        // Arrange
        var boleto = BoletoReservado();
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(boleto);
        _pasarelaPago.CobrarAsync(Arg.Any<SolicitudCobro>()).Returns(new ResultadoCobro(true, "PAY01"));

        // Act
        var resultado = await _boletoService.PagarAsync(CodigoBoleto, _pagoValido);

        // Assert
        await _boletoRepository.Received(1).RegistrarPagoAsync(boleto, Arg.Is<Pago>(p =>
            p.BoletoId == 120 && p.Estado == EstadoPago.Aprobado && p.NumeroOperacion == "PAY01"
            && p.Monto == 69.90m && p.Fecha == Ahora));
        Assert.Equal(CodigoBoleto, resultado.Codigo);
        Assert.Equal(EstadoBoleto.Pagado, resultado.Estado);
        Assert.Equal("PAY01", resultado.NumeroOperacion);
        Assert.Equal(Ahora, resultado.FechaPago);
        Assert.Equal(69.90m, resultado.Monto);
    }

    [Fact]
    public async Task PagarAsync_PagoRechazado_GuardaRechazoYLanzaPagoRechazado()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(BoletoReservado());
        _pasarelaPago.CobrarAsync(Arg.Any<SolicitudCobro>()).Returns(new ResultadoCobro(false, "PAY02"));

        // Act
        var ex = await Assert.ThrowsAsync<PagoRechazadoException>(() => _boletoService.PagarAsync(CodigoBoleto, _pagoValido));

        // Assert
        Assert.Equal(402, ex.StatusCode);
        Assert.Equal("Pago rechazado", ex.Message);
        await _boletoRepository.Received(1).RegistrarPagoRechazadoAsync(Arg.Is<Pago>(p =>
            p.BoletoId == 120 && p.Estado == EstadoPago.Rechazado && p.NumeroOperacion == "PAY02"
            && p.Monto == 69.90m && p.Fecha == Ahora));
        await _boletoRepository.DidNotReceive().RegistrarPagoAsync(Arg.Any<Boleto>(), Arg.Any<Pago>());
    }

    [Fact]
    public async Task PagarAsync_BoletoPagado_LanzaConflictoYNoCobra()
    {
        // Arrange
        var boleto = BoletoReservado();
        boleto.Estado = EstadoBoleto.Pagado;
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(boleto);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => _boletoService.PagarAsync(CodigoBoleto, _pagoValido));

        // Assert
        Assert.Equal("Este boleto ya fue pagado", ex.Message);
        await _pasarelaPago.DidNotReceive().CobrarAsync(Arg.Any<SolicitudCobro>());
    }

    [Fact]
    public async Task PagarAsync_ReservaVencida_LanzaConflictoYNoCobra()
    {
        // Arrange
        var boleto = BoletoReservado();
        boleto.ReservadoHasta = Ahora.AddMinutes(-1);
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(boleto);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => _boletoService.PagarAsync(CodigoBoleto, _pagoValido));

        // Assert
        Assert.Equal("Tu reserva venció, elige el asiento otra vez", ex.Message);
        await _pasarelaPago.DidNotReceive().CobrarAsync(Arg.Any<SolicitudCobro>());
    }

    [Fact]
    public async Task PagarAsync_BoletoAnulado_LanzaConflictoYNoCobra()
    {
        // Arrange
        var boleto = BoletoReservado();
        boleto.Estado = EstadoBoleto.Anulado;
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(boleto);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => _boletoService.PagarAsync(CodigoBoleto, _pagoValido));

        // Assert
        Assert.Equal("Tu reserva venció, elige el asiento otra vez", ex.Message);
        await _pasarelaPago.DidNotReceive().CobrarAsync(Arg.Any<SolicitudCobro>());
    }

    [Fact]
    public async Task PagarAsync_DosPagosALaVez_CobraUnaSolaVez()
    {
        // Arrange
        var cobroPendiente = new TaskCompletionSource<ResultadoCobro>();
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(BoletoReservado());
        _boletoRepository.ApartarParaPagoAsync(120, Ahora).Returns(true, false);
        _pasarelaPago.CobrarAsync(Arg.Any<SolicitudCobro>()).Returns(cobroPendiente.Task);

        // Act
        var primero = _boletoService.PagarAsync(CodigoBoleto, _pagoValido);
        var segundo = _boletoService.PagarAsync(CodigoBoleto, _pagoValido);
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => segundo);
        cobroPendiente.SetResult(new ResultadoCobro(true, "PAY01"));
        var resultado = await primero;

        // Assert
        Assert.Equal("Ya hay un pago en proceso para este boleto", ex.Message);
        Assert.Equal(EstadoBoleto.Pagado, resultado.Estado);
        await _pasarelaPago.Received(1).CobrarAsync(Arg.Any<SolicitudCobro>());
    }

    [Fact]
    public async Task PagarAsync_PagoEnProceso_LanzaConflictoYNoCobra()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(BoletoReservado());
        _boletoRepository.ApartarParaPagoAsync(120, Ahora).Returns(false);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => _boletoService.PagarAsync(CodigoBoleto, _pagoValido));

        // Assert
        Assert.Equal(409, ex.StatusCode);
        Assert.Equal("Ya hay un pago en proceso para este boleto", ex.Message);
        await _pasarelaPago.DidNotReceive().CobrarAsync(Arg.Any<SolicitudCobro>());
        await _boletoRepository.DidNotReceive().RegistrarPagoAsync(Arg.Any<Boleto>(), Arg.Any<Pago>());
        await _boletoRepository.DidNotReceive().RegistrarPagoRechazadoAsync(Arg.Any<Pago>());
    }

    // ===== RenovarAsync (HU-08) =====

    private Boleto BoletoVencido() => new()
    {
        Id = 120,
        Codigo = CodigoBoleto,
        ViajeId = 1,
        NumeroAsiento = 5,
        Estado = EstadoBoleto.Reservado,
        Dni = "46348500",
        Nombres = "Ericson",
        Apellidos = "Cruz",
        Correo = "ericson@gmail.com",
        Celular = "987654321",
        ReservadoHasta = Ahora.AddMinutes(-1)
    };

    private void PrepararRenovacion(Boleto boleto, DateTime salida, params Boleto[] boletosDelViaje)
    {
        _boletoRepository.ObtenerPorCodigoAsync(CodigoBoleto).Returns(boleto);
        _viajeRepository.ObtenerPorIdAsync(1).Returns(new Viaje { Id = 1, Salida = salida, Boletos = boletosDelViaje });
    }

    [Fact]
    public async Task RenovarAsync_AsientoLibre_CreaReservaConLosMismosDatosYAnulaLaVencida()
    {
        // Arrange
        var boleto = BoletoVencido();
        PrepararRenovacion(boleto, Ahora.AddDays(1), boleto);

        // Act
        var resultado = await _boletoService.RenovarAsync(CodigoBoleto);

        // Assert
        Assert.Equal(1, resultado.ViajeId);
        Assert.Equal(5, resultado.NumeroAsiento);
        Assert.Equal(EstadoBoleto.Reservado, resultado.Estado);
        Assert.Equal(Ahora.AddMinutes(15), resultado.ReservadoHasta);
        await _boletoRepository.Received(1).ReservarAsync(Arg.Is<Boleto>(b =>
            b.Dni == boleto.Dni && b.Nombres == boleto.Nombres && b.Apellidos == boleto.Apellidos
            && b.Correo == boleto.Correo && b.Celular == boleto.Celular), boleto);
    }

    [Fact]
    public async Task RenovarAsync_ReservaVencidaDeOtraPersona_CopiaLosDatosPropiosYAnulaLaOtra()
    {
        // Arrange
        var boleto = BoletoVencido();
        boleto.Estado = EstadoBoleto.Anulado;
        var deOtraPersona = BoletoVencido();
        deOtraPersona.Id = 121;
        deOtraPersona.Dni = "11111111";
        PrepararRenovacion(boleto, Ahora.AddDays(1), boleto, deOtraPersona);

        // Act
        await _boletoService.RenovarAsync(CodigoBoleto);

        // Assert
        await _boletoRepository.Received(1).ReservarAsync(Arg.Is<Boleto>(b => b.Dni == "46348500"), deOtraPersona);
    }

    [Fact]
    public async Task RenovarAsync_AsientoTomado_LanzaConflicto()
    {
        // Arrange
        var boleto = BoletoVencido();
        boleto.Estado = EstadoBoleto.Anulado;
        var deOtraPersona = BoletoVencido();
        deOtraPersona.ReservadoHasta = Ahora.AddMinutes(10);
        PrepararRenovacion(boleto, Ahora.AddDays(1), boleto, deOtraPersona);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => _boletoService.RenovarAsync(CodigoBoleto));

        // Assert
        Assert.Equal("El asiento ya fue reservado", ex.Message);
        await _boletoRepository.DidNotReceive().ReservarAsync(Arg.Any<Boleto>(), Arg.Any<Boleto?>());
    }

    [Theory]
    [InlineData(-60)] // salió hace 1 hora
    [InlineData(0)]   // sale justo ahora
    public async Task RenovarAsync_ViajeYaSalio_LanzaErrorEnViajeId(int minutosDesdeAhora)
    {
        // Arrange
        var boleto = BoletoVencido();
        PrepararRenovacion(boleto, Ahora.AddMinutes(minutosDesdeAhora), boleto);

        // Act
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _boletoService.RenovarAsync(CodigoBoleto));

        // Assert
        Assert.Equal(["El viaje ya salió, no se puede renovar."], ex.Errores["viajeId"]);
        await _boletoRepository.DidNotReceive().ReservarAsync(Arg.Any<Boleto>(), Arg.Any<Boleto?>());
    }

    [Theory]
    [InlineData(EstadoBoleto.Pagado, -1, null, "Este boleto ya fue pagado")]
    [InlineData(EstadoBoleto.Reservado, 10, null, "Tu reserva sigue vigente")]
    [InlineData(EstadoBoleto.Reservado, -1, 1, "Ya hay un pago en proceso para este boleto")]
    public async Task RenovarAsync_BoletoNoRenovable_LanzaConflicto(
        EstadoBoleto estado, int minutosReserva, int? minutosPago, string mensaje)
    {
        // Arrange
        var boleto = BoletoVencido();
        boleto.Estado = estado;
        boleto.ReservadoHasta = Ahora.AddMinutes(minutosReserva);
        boleto.PagoEnProcesoHasta = minutosPago is null ? null : Ahora.AddMinutes(minutosPago.Value);
        PrepararRenovacion(boleto, Ahora.AddDays(1), boleto);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictoException>(() => _boletoService.RenovarAsync(CodigoBoleto));

        // Assert
        Assert.Equal(mensaje, ex.Message);
        await _boletoRepository.DidNotReceive().ReservarAsync(Arg.Any<Boleto>(), Arg.Any<Boleto?>());
    }

    [Fact]
    public async Task RenovarAsync_BoletoNoExiste_LanzaNoEncontrado()
    {
        // Arrange
        _boletoRepository.ObtenerPorCodigoAsync(Arg.Any<Guid>()).Returns((Boleto?)null);

        // Act
        var ex = await Assert.ThrowsAsync<NoEncontradoException>(() => _boletoService.RenovarAsync(Guid.NewGuid()));

        // Assert
        Assert.Equal("El boleto no existe", ex.Message);
    }
}
