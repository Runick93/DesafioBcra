namespace DesafioBcra.Application.DTOs;

public sealed record CuentaDetalleDto(
    int Id,
    int IdCliente,
    string Numero,
    string CodSucursal,
    decimal Saldo,
    IReadOnlyList<MovimientoDto> Movimientos);
