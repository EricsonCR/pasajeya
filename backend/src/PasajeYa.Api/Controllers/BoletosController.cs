using Microsoft.AspNetCore.Mvc;
using PasajeYa.Application.Dtos;
using PasajeYa.Application.Interfaces;

namespace PasajeYa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BoletosController : ControllerBase
{
    private readonly IBoletoService _boletoService;

    public BoletosController(IBoletoService boletoService)
    {
        _boletoService = boletoService;
    }

    [HttpPost]
    public async Task<ActionResult<BoletoDto>> ReservarAsiento([FromBody] ReservarBoletoRequest request)
    {
        var boleto = await _boletoService.ReservarAsync(request);
        return StatusCode(StatusCodes.Status201Created, boleto);
    }

    [HttpGet("{codigo:guid}")]
    public async Task<ActionResult<DetalleBoletoDto>> ObtenerPorCodigo(Guid codigo)
    {
        var detalleBoleto = await _boletoService.ObtenerAsync(codigo);
        return Ok(detalleBoleto);
    }

    [HttpPost("{codigo:guid}/pago")]
    public async Task<ActionResult<PagoDto>> Pagar(Guid codigo, [FromBody] PagarBoletoRequest request)
    {
        var pago = await _boletoService.PagarAsync(codigo, request);
        return Ok(pago);
    }

    [HttpPost("{codigo:guid}/renovacion")]
    public async Task<ActionResult<BoletoDto>> Renovar([FromRoute] Guid codigo)
    {
        var boleto = await _boletoService.RenovarAsync(codigo);
        return StatusCode(StatusCodes.Status201Created, boleto);
    }
}