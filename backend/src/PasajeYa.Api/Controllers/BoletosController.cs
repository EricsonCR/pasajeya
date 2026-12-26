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

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DetalleBoletoDto>> ObtenerPorId(int id)
    {
        var detalleBoleto = await _boletoService.ObtenerAsync(id);
        return Ok(detalleBoleto);
    }

    [HttpPost("{id:int}/pago")]
    public async Task<ActionResult<PagoDto>> Pagar(int id, [FromBody] PagarBoletoRequest request)
    {
        var pago = await _boletoService.PagarAsync(id, request);
        return Ok(pago);
    }

    [HttpPost("{id:int}/renovacion")]
    public async Task<ActionResult<BoletoDto>> Renovar([FromRoute] int id)
    {
        var boleto = await _boletoService.RenovarAsync(id);
        return StatusCode(StatusCodes.Status201Created, boleto);
    }
}