namespace DesafioBcra.Application.DTOs;

public sealed record ClienteDetalleDto(
    int Id,
    string Nombre,
    string Apellido,
    string Cuit,
    IReadOnlyList<CuentaDto> Cuentas,
    SituacionCrediticiaDto? SituacionBcra);
