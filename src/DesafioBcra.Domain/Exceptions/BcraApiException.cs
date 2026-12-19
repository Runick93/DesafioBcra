namespace DesafioBcra.Domain.Exceptions;

/// <summary>
/// Error al consumir la API del BCRA: respuesta no exitosa, timeout o error de red.
/// </summary>
public sealed class BcraApiException : Exception
{
    public int? StatusCode { get; }

    public BcraApiException(string message, int? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}
