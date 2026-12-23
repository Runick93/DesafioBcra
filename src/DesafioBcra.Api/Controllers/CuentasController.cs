using DesafioBcra.Application.DTOs;
using DesafioBcra.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DesafioBcra.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class CuentasController(ICuentaService cuentaService) : ControllerBase
{
    [HttpGet("{id:int}")]
    [ProducesResponseType<CuentaDetalleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentaDetalleDto>> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        var cuenta = await cuentaService.ObtenerPorIdConMovimientosAsync(id, cancellationToken);
        if (cuenta is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Cuenta no encontrada",
                Detail = $"No existe una cuenta registrada con el identificador {id}."
            });
        }

        return Ok(cuenta);
    }
}
