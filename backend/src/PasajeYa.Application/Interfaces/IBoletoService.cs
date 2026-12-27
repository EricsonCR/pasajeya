using PasajeYa.Application.Dtos;

namespace PasajeYa.Application.Interfaces;

public interface IBoletoService
{
    Task<BoletoDto> ReservarAsync(ReservarBoletoRequest request);
    Task<DetalleBoletoDto> ObtenerAsync(Guid codigo);
    Task<PagoDto> PagarAsync(Guid codigo, PagarBoletoRequest request);
    Task<BoletoDto> RenovarAsync(Guid codigo);
}