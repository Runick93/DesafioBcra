namespace DesafioBcra.Domain.Models;

public sealed record PeriodoDeuda(
    string Periodo,
    IReadOnlyList<EntidadDeuda> Entidades);
