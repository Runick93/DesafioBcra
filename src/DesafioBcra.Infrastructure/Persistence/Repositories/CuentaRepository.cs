using Dapper;
using DesafioBcra.Domain.Entities;
using DesafioBcra.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DesafioBcra.Infrastructure.Persistence.Repositories;

public sealed class CuentaRepository(
    IDbConnectionFactory connectionFactory,
    ILogger<CuentaRepository> logger) : ICuentaRepository
{
    public async Task<IReadOnlyList<Cuenta>> ObtenerPorClienteIdAsync(int clienteId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                idCliente AS IdCliente,
                numero AS Numero,
                codSucursal AS CodSucursal,
                saldo AS Saldo,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM Cuentas
            WHERE idCliente = @ClienteId
            ORDER BY id;
            """;

        logger.LogInformation("Executing SQL query for ClienteId {ClienteId}: {Query}", clienteId, sql);

        using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, new { ClienteId = clienteId }, cancellationToken: cancellationToken);
        var cuentas = await connection.QueryAsync<Cuenta>(command);

        return cuentas.AsList();
    }

    public async Task<Cuenta?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                idCliente AS IdCliente,
                numero AS Numero,
                codSucursal AS CodSucursal,
                saldo AS Saldo,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM Cuentas
            WHERE id = @Id;
            """;

        logger.LogInformation("Executing SQL query for CuentaId {CuentaId}: {Query}", id, sql);

        using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<Cuenta>(command);
    }

    public async Task<IReadOnlyList<Movimiento>> ObtenerMovimientosPorCuentaIdAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                idCuenta AS IdCuenta,
                fecha AS Fecha,
                tipo AS Tipo,
                descripcion AS Descripcion,
                importe AS Importe,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM Movimientos
            WHERE idCuenta = @CuentaId
            ORDER BY fecha DESC, id DESC;
            """;

        logger.LogInformation("Executing SQL query for CuentaId {CuentaId} movimientos: {Query}", cuentaId, sql);

        using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, new { CuentaId = cuentaId }, cancellationToken: cancellationToken);
        var movimientos = await connection.QueryAsync<Movimiento>(command);

        return movimientos.AsList();
    }
}
