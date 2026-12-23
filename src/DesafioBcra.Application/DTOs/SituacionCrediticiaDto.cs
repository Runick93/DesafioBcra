namespace DesafioBcra.Application.DTOs;

public sealed record SituacionCrediticiaDto(
    long Identificacion,
    string Denominacion,
    IReadOnlyList<PeriodoDeudaDto> Periodos);

public sealed record PeriodoDeudaDto(
    string Periodo,
    IReadOnlyList<EntidadDeudaDto> Entidades);

public sealed record EntidadDeudaDto(
    string Entidad,
    int Situacion,
    DateOnly? FechaSit1,
    decimal Monto,
    int DiasAtrasoPago,
    bool Refinanciaciones,
    bool RecategorizacionOblig,
    bool SituacionJuridica,
    bool IrrecDisposicionTecnica,
    bool EnRevision,
    bool ProcesoJud);
