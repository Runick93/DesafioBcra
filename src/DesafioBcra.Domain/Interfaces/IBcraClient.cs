using DesafioBcra.Domain.Models;

namespace DesafioBcra.Domain.Interfaces;

public interface IBcraClient
{
    /// <summary>
    /// Consulta la situación crediticia de un CUIT en la Central de Deudores del BCRA.
    /// </summary>
    /// <returns>La situación crediticia, o <c>null</c> si el BCRA no tiene datos para ese CUIT.</returns>
    /// <exception cref="ArgumentException">El CUIT no tiene 11 dígitos.</exception>
    /// <exception cref="Exceptions.BcraApiException">Respuesta no exitosa, timeout o error de red.</exception>
    Task<SituacionCrediticia?> ObtenerDeudasAsync(string cuit, CancellationToken cancellationToken = default);
}
