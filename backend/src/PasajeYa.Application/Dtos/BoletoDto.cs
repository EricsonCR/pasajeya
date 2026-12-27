using PasajeYa.Domain.Enums;

namespace PasajeYa.Application.Dtos;

public record BoletoDto(
    Guid Codigo,
    int ViajeId,
    int NumeroAsiento,
    EstadoBoleto Estado,
    DateTime? ReservadoHasta
);