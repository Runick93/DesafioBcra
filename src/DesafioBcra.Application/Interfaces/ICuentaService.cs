using DesafioBcra.Application.DTOs;

namespace DesafioBcra.Application.Interfaces;

public interface ICuentaService
{
    Task<CuentaDetalleDto?> ObtenerPorIdConMovimientosAsync(int id, CancellationToken cancellationToken = default);
}
