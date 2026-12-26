using System.Text.RegularExpressions;
using PasajeYa.Application.Dtos;
using PasajeYa.Application.Exceptions;
using PasajeYa.Application.Interfaces;
using PasajeYa.Domain.Entities;
using PasajeYa.Domain.Enums;

namespace PasajeYa.Application.Services;

public class BoletoService : IBoletoService
{
    private const string CorreoPatron = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
    private readonly IBoletoRepository _boletoRepository;
    private readonly IViajeRepository _viajeRepository;
    private readonly TimeProvider _timeProvider;
    private readonly IPasarelaPago _pasarelaPago;

    public BoletoService(IBoletoRepository boletoRepository, IViajeRepository viajeRepository, TimeProvider timeProvider, IPasarelaPago pasarelaPago)
    {
        _boletoRepository = boletoRepository;
        _viajeRepository = viajeRepository;
        _timeProvider = timeProvider;
        _pasarelaPago = pasarelaPago;
    }

    public async Task<DetalleBoletoDto> ObtenerAsync(int boletoId)
    {
        var boleto = await _boletoRepository.ObtenerPorIdAsync(boletoId);
        if (boleto is null)
            throw new NoEncontradoException($"El boleto {boletoId} no existe");

        var pagoAprobado = boleto.Pagos.FirstOrDefault(x => x.Estado == EstadoPago.Aprobado);

        return new DetalleBoletoDto(
            boleto.Id,
            boleto.ViajeId,
            boleto.Estado,
            boleto.Viaje!.Ruta!.Origen!.Nombre,
            boleto.Viaje!.Ruta!.Destino!.Nombre,
            boleto.Viaje!.Salida,
            boleto.NumeroAsiento,
            boleto.Viaje!.Precio,
            boleto.Nombres,
            boleto.Apellidos,
            boleto.Dni,
            boleto.ReservadoHasta,
            pagoAprobado?.NumeroOperacion,
            pagoAprobado?.Fecha
        );
    }

    public async Task<PagoDto> PagarAsync(int boletoId, PagarBoletoRequest request)
    {
        var errores = ValidarPago(request);
        var ahora = _timeProvider.GetLocalNow().DateTime;
        var boleto = await _boletoRepository.ObtenerPorIdAsync(boletoId);

        if (boleto is null)
            throw new NoEncontradoException($"El boleto {boletoId} no existe");

        if (errores.Count > 0)
            throw new ValidacionException("Error al validar datos de pago", errores);

        if (boleto.Estado == EstadoBoleto.Pagado)
            throw new ConflictoException("Este boleto ya fue pagado");

        if (!boleto.EstadoActivo(ahora))
            throw new ConflictoException("Tu reserva venció, elige el asiento otra vez");

        var monto = boleto.Viaje!.Precio;
        var solicitudCobro = new SolicitudCobro
        (
            boletoId,
            request.Token,
            request.MedioPago,
            request.Cuotas,
            request.CorreoPagador,
            monto,
            request.ClaveIdempotencia
        );

        var apartado = await _boletoRepository.ApartarParaPagoAsync(boletoId, ahora);
        if (!apartado)
            throw new ConflictoException("Ya hay un pago en proceso para este boleto");

        var resultado = await _pasarelaPago.CobrarAsync(solicitudCobro);

        var pago = new Pago
        {
            Estado = resultado.Aprobado ? EstadoPago.Aprobado : EstadoPago.Rechazado,
            NumeroOperacion = resultado.NumeroOperacion,
            Monto = monto,
            Fecha = ahora,
            BoletoId = boletoId
        };

        if (!resultado.Aprobado)
        {
            await _boletoRepository.RegistrarPagoRechazadoAsync(pago);
            throw new PagoRechazadoException("Pago rechazado");
        }

        await _boletoRepository.RegistrarPagoAsync(boleto, pago);

        return new PagoDto(
            boleto.Id,
            EstadoBoleto.Pagado,
            resultado.NumeroOperacion,
            ahora,
            monto
        );
    }

    public async Task<BoletoDto> ReservarAsync(ReservarBoletoRequest request)
    {
        var errores = Validar(request);
        var ahora = _timeProvider.GetLocalNow().DateTime;
        var viaje = await _viajeRepository.ObtenerPorIdAsync(request.ViajeId);

        if (viaje is null)
            throw new NoEncontradoException($"El viaje {request.ViajeId} no existe");

        if (request.NumeroAsiento < 1 || request.NumeroAsiento > viaje.Bus!.Capacidad)
            errores["numeroAsiento"] = [$"El asiento {request.NumeroAsiento} está fuera de la capacidad del bus."];

        if (viaje.Salida <= ahora)
            errores["viajeId"] = ["El viaje ya salió, no se puede reservar."];

        if (errores.Count > 0)
            throw new ValidacionException("Error al validar datos de reserva", errores);

        if (viaje.AsientoOcupado(request.NumeroAsiento, ahora))
            throw new ConflictoException($"El número asiento {request.NumeroAsiento} ya está ocupado");

        var boletoVencido = viaje.Boletos
            .FirstOrDefault(b => b.NumeroAsiento == request.NumeroAsiento && b.Estado == EstadoBoleto.Reservado);

        var boletoNuevo = new Boleto
        {
            ViajeId = request.ViajeId,
            NumeroAsiento = request.NumeroAsiento,
            Estado = EstadoBoleto.Reservado,
            Dni = request.Dni,
            Nombres = request.Nombres,
            Apellidos = request.Apellidos,
            Correo = request.Correo,
            Celular = request.Celular,
            ReservadoHasta = ahora.AddMinutes(15)
        };

        await _boletoRepository.ReservarAsync(boletoNuevo, boletoVencido);

        return new BoletoDto(
            boletoNuevo.Id,
            boletoNuevo.ViajeId,
            boletoNuevo.NumeroAsiento,
            boletoNuevo.Estado,
            boletoNuevo.ReservadoHasta
        );

    }

    public async Task<BoletoDto> RenovarAsync(int boletoId)
    {
        var errores = new Dictionary<string, string[]>();
        var ahora = _timeProvider.GetLocalNow().DateTime;
        var boleto = await _boletoRepository.ObtenerPorIdAsync(boletoId);
        if (boleto is null)
            throw new NoEncontradoException($"El boleto {boletoId} no existe");

        if (boleto.Estado == EstadoBoleto.Pagado)
            throw new ConflictoException("Este boleto ya fue pagado");

        if (boleto.EstadoActivo(ahora))
            throw new ConflictoException("Tu reserva sigue vigente");

        if (boleto.PagoEnProcesoHasta > ahora)
            throw new ConflictoException("Ya hay un pago en proceso para este boleto");

        var viaje = await _viajeRepository.ObtenerPorIdAsync(boleto.ViajeId);
        if (viaje!.Salida <= ahora)
            errores["viajeId"] = ["El viaje ya salió, no se puede renovar."];

        if (viaje.AsientoOcupado(boleto.NumeroAsiento, ahora))
            throw new ConflictoException("El asiento ya fue reservado");

        if (errores.Count > 0)
            throw new ValidacionException("Error al validar datos de renovación", errores);

        var boletoVencido = viaje.Boletos
            .FirstOrDefault(b => b.NumeroAsiento == boleto.NumeroAsiento && b.Estado == EstadoBoleto.Reservado);

        var boletoNuevo = new Boleto
        {
            ViajeId = boleto.ViajeId,
            NumeroAsiento = boleto.NumeroAsiento,
            Estado = EstadoBoleto.Reservado,
            Dni = boleto.Dni,
            Nombres = boleto.Nombres,
            Apellidos = boleto.Apellidos,
            Correo = boleto.Correo,
            Celular = boleto.Celular,
            ReservadoHasta = ahora.AddMinutes(15)
        };

        await _boletoRepository.ReservarAsync(boletoNuevo, boletoVencido);

        return new BoletoDto(
            boletoNuevo.Id,
            boletoNuevo.ViajeId,
            boletoNuevo.NumeroAsiento,
            boletoNuevo.Estado,
            boletoNuevo.ReservadoHasta
        );
    }

    private Dictionary<string, string[]> Validar(ReservarBoletoRequest request)
    {
        var errores = new Dictionary<string, string[]>();

        if (!Regex.IsMatch(request.Dni ?? "", @"^\d{8}$"))
            errores["dni"] = ["El DNI debe tener 8 dígitos."];

        if (string.IsNullOrWhiteSpace(request.Nombres))
            errores["nombres"] = ["Los nombres son obligatorios."];

        if (string.IsNullOrWhiteSpace(request.Apellidos))
            errores["apellidos"] = ["Los apellidos son obligatorios."];

        if (string.IsNullOrWhiteSpace(request.Correo))
            errores["correo"] = ["El correo es obligatorio."];
        else if (!Regex.IsMatch(request.Correo, CorreoPatron))
            errores["correo"] = ["El correo no es válido."];

        if (!string.IsNullOrWhiteSpace(request.Celular) &&
            !Regex.IsMatch(request.Celular, @"^\d{9}$"))
            errores["celular"] = ["El celular debe tener 9 dígitos."];

        return errores;
    }

    private static Dictionary<string, string[]> ValidarPago(PagarBoletoRequest request)
    {
        var errores = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Token))
            errores["token"] = ["El token es obligatorio."];

        if (string.IsNullOrWhiteSpace(request.MedioPago))
            errores["medioPago"] = ["El medio de pago es obligatorio."];

        if (request.Cuotas < 1)
            errores["cuotas"] = ["Las cuotas deben ser 1 o más."];

        if (string.IsNullOrWhiteSpace(request.CorreoPagador))
            errores["correoPagador"] = ["El correo del pagador es obligatorio."];
        else if (!Regex.IsMatch(request.CorreoPagador, CorreoPatron))
            errores["correoPagador"] = ["El correo del pagador no es válido."];

        if (string.IsNullOrWhiteSpace(request.ClaveIdempotencia))
            errores["claveIdempotencia"] = ["La clave de idempotencia es obligatoria."];

        return errores;
    }
}