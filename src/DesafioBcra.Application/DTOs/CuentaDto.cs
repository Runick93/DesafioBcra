namespace DesafioBcra.Application.DTOs;

public sealed record CuentaDto(
    int Id,
    string Numero,
    string CodSucursal,
    decimal Saldo);
