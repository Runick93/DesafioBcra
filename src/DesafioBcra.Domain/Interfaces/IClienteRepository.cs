using DesafioBcra.Domain.Entities;

namespace DesafioBcra.Domain.Interfaces;

public interface IClienteRepository
{
    Task<IReadOnlyList<Cliente>> ObtenerTodosAsync(CancellationToken cancellationToken = default);
    Task<Cliente?> ObtenerPorCuitAsync(string cuit, CancellationToken cancellationToken = default);
}
