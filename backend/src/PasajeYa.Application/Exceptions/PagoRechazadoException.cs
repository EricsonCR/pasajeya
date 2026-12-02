using System.Net;

namespace PasajeYa.Application.Exceptions;

public sealed class PagoRechazadoException : AppException
{
    public PagoRechazadoException(string mensaje) : base(mensaje, (int)HttpStatusCode.PaymentRequired) { }
}