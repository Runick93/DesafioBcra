using Dapper;
using DesafioBcra.Domain.Entities;
using DesafioBcra.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DesafioBcra.Infrastructure.Persistence.Repositories;

public sealed class ClienteRepository(
    IDbConnectionFactory connectionFactory,
    ILogger<ClienteRepository> logger) : IClienteRepository
{
    public async Task<IReadOnlyList<Cliente>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                nombre AS Nombre,
                apellido AS Apellido,
                cuit AS Cuit,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM Clientes
            ORDER BY id;
            """;

        logger.LogInformation("Executing SQL query: {Query}", sql);

        using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, cancellationToken: cancellationToken);
        var clientes = await connection.QueryAsync<Cliente>(command);

        return clientes.AsList();
    }

    public async Task<Cliente?> ObtenerPorCuitAsync(string cuit, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                nombre AS Nombre,
                apellido AS Apellido,
                cuit AS Cuit,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM Clientes
            WHERE cuit = @Cuit;
            """;

        logger.LogInformation("Executing SQL query for CUIT {Cuit}: {Query}", cuit, sql);

        using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, new { Cuit = cuit }, cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<Cliente>(command);
    }
}
