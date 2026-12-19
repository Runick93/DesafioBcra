namespace DesafioBcra.Domain.Models;

public sealed record EntidadDeuda(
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
