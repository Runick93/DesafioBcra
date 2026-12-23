using DesafioBcra.Application.DTOs;
using DesafioBcra.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DesafioBcra.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class ClientesController(IClienteService clienteService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ClienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClienteDto>>> ObtenerTodos(CancellationToken cancellationToken)
    {
        var clientes = await clienteService.ObtenerTodosAsync(cancellationToken);
        return Ok(clientes);
    }

    [HttpGet("{cuit}")]
    [ProducesResponseType<ClienteDetalleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ClienteDetalleDto>> ObtenerPorCuit(string cuit, CancellationToken cancellationToken)
    {
        var cliente = await clienteService.ObtenerPorCuitAsync(cuit, cancellationToken);
        if (cliente is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Cliente no encontrado",
                Detail = $"No existe un cliente registrado con el CUIT {cuit}."
            });
        }

        return Ok(cliente);
    }
}
