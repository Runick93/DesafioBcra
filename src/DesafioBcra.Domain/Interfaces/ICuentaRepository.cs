using DesafioBcra.Domain.Entities;

namespace DesafioBcra.Domain.Interfaces;

public interface ICuentaRepository
{
    Task<IReadOnlyList<Cuenta>> ObtenerPorClienteIdAsync(int clienteId, CancellationToken cancellationToken = default);
    Task<Cuenta?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movimiento>> ObtenerMovimientosPorCuentaIdAsync(int cuentaId, CancellationToken cancellationToken = default);
}
