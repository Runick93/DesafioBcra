using Dapper;
using DesafioBcra.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DesafioBcra.Infrastructure.HealthChecks;

public sealed class SqliteHealthCheck(IDbConnectionFactory connectionFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
            var command = new CommandDefinition("SELECT 1;", cancellationToken: cancellationToken);
            await connection.ExecuteScalarAsync<int>(command);

            return HealthCheckResult.Healthy("La base de datos SQLite está disponible.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("No se puede conectar con la base de datos SQLite.", ex);
        }
    }
}
