using PasajeYa.Domain.Enums;

namespace PasajeYa.Application.Dtos;

public record PagoDto(
    Guid Codigo,
    EstadoBoleto Estado,
    string NumeroOperacion,
    DateTime FechaPago,
    decimal Monto
);