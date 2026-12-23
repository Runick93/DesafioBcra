using DesafioBcra.Application.DTOs;
using DesafioBcra.Application.Interfaces;
using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Domain.Models;

namespace DesafioBcra.Application.Services;

public sealed class ClienteService(
    IClienteRepository clienteRepository,
    ICuentaRepository cuentaRepository,
    IBcraClient bcraClient) : IClienteService
{
    public async Task<IReadOnlyList<ClienteDto>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        var clientes = await clienteRepository.ObtenerTodosAsync(cancellationToken);

        return clientes
            .Select(c => new ClienteDto(c.Id, c.Nombre, c.Apellido, c.Cuit))
            .ToList();
    }

    public async Task<ClienteDetalleDto?> ObtenerPorCuitAsync(string cuit, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cuit) || cuit.Length != 11 || !cuit.All(char.IsDigit))
        {
            throw new ArgumentException("El CUIT debe contener exactamente 11 dígitos numéricos.", nameof(cuit));
        }

        var cliente = await clienteRepository.ObtenerPorCuitAsync(cuit, cancellationToken);
        if (cliente is null)
        {
            return null;
        }

        var cuentas = await cuentaRepository.ObtenerPorClienteIdAsync(cliente.Id, cancellationToken);
        var situacionBcra = await bcraClient.ObtenerDeudasAsync(cuit, cancellationToken);

        var cuentasDto = cuentas
            .Select(c => new CuentaDto(c.Id, c.Numero, c.CodSucursal, c.Saldo))
            .ToList();

        return new ClienteDetalleDto(
            cliente.Id,
            cliente.Nombre,
            cliente.Apellido,
            cliente.Cuit,
            cuentasDto,
            MapSituacion(situacionBcra));
    }

    private static SituacionCrediticiaDto? MapSituacion(SituacionCrediticia? situacion)
    {
        if (situacion is null)
        {
            return null;
        }

        var periodos = situacion.Periodos
            .Select(p => new PeriodoDeudaDto(
                p.Periodo,
                p.Entidades
                    .Select(e => new EntidadDeudaDto(
                        e.Entidad,
                        e.Situacion,
                        e.FechaSit1,
                        e.Monto,
                        e.DiasAtrasoPago,
                        e.Refinanciaciones,
                        e.RecategorizacionOblig,
                        e.SituacionJuridica,
                        e.IrrecDisposicionTecnica,
                        e.EnRevision,
                        e.ProcesoJud))
                    .ToList()))
            .ToList();

        return new SituacionCrediticiaDto(
            situacion.Identificacion,
            situacion.Denominacion,
            periodos);
    }
}
