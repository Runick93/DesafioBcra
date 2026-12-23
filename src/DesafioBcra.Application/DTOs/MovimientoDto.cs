namespace DesafioBcra.Application.DTOs;

public sealed record MovimientoDto(
    int Id,
    DateTime Fecha,
    string Tipo,
    string Descripcion,
    decimal Importe);
