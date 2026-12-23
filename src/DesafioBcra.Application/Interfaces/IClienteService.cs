using DesafioBcra.Application.DTOs;

namespace DesafioBcra.Application.Interfaces;

public interface IClienteService
{
    Task<IReadOnlyList<ClienteDto>> ObtenerTodosAsync(CancellationToken cancellationToken = default);
    Task<ClienteDetalleDto?> ObtenerPorCuitAsync(string cuit, CancellationToken cancellationToken = default);
}
