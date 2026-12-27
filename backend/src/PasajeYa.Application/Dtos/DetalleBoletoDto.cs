using PasajeYa.Domain.Enums;

namespace PasajeYa.Application.Dtos;

public record DetalleBoletoDto(
    Guid Codigo,
    int ViajeId,
    EstadoBoleto Estado,
    string Origen,
    string Destino,
    DateTime Salida,
    int NumeroAsiento,
    decimal Precio,
    string Nombres,
    string Apellidos,
    string Dni,
    DateTime? ReservadoHasta,
    string? NumeroOperacion,
    DateTime? FechaPago
);