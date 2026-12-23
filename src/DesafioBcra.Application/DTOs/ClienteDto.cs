namespace DesafioBcra.Application.DTOs;

public sealed record ClienteDto(
    int Id,
    string Nombre,
    string Apellido,
    string Cuit);
