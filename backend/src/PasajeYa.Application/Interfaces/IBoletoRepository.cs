using PasajeYa.Domain.Entities;

namespace PasajeYa.Application.Interfaces;

public interface IBoletoRepository
{
    Task ReservarAsync(Boleto boletoNuevo, Boleto? boletoVencido);
    Task<Boleto?> ObtenerPorCodigoAsync(Guid codigo);
    Task RegistrarPagoAsync(Boleto boleto, Pago pago);
    Task RegistrarPagoRechazadoAsync(Pago pago);
    Task<bool> ApartarParaPagoAsync(int boletoId, DateTime ahora);
}