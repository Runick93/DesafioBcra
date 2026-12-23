using DesafioBcra.Application.DTOs;
using DesafioBcra.Application.Interfaces;
using DesafioBcra.Domain.Interfaces;

namespace DesafioBcra.Application.Services;

public sealed class CuentaService(ICuentaRepository cuentaRepository) : ICuentaService
{
    public async Task<CuentaDetalleDto?> ObtenerPorIdConMovimientosAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException("El identificador de cuenta debe ser mayor a cero.", nameof(id));
        }

        var cuenta = await cuentaRepository.ObtenerPorIdAsync(id, cancellationToken);
        if (cuenta is null)
        {
            return null;
        }

        var movimientos = await cuentaRepository.ObtenerMovimientosPorCuentaIdAsync(cuenta.Id, cancellationToken);

        var movimientosDto = movimientos
            .Select(m => new MovimientoDto(m.Id, m.Fecha, m.Tipo, m.Descripcion, m.Importe))
            .ToList();

        return new CuentaDetalleDto(
            cuenta.Id,
            cuenta.IdCliente,
            cuenta.Numero,
            cuenta.CodSucursal,
            cuenta.Saldo,
            movimientosDto);
    }
}
