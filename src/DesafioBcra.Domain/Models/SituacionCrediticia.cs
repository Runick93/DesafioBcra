namespace DesafioBcra.Domain.Models;

public sealed record SituacionCrediticia(
    long Identificacion,
    string Denominacion,
    IReadOnlyList<PeriodoDeuda> Periodos);
