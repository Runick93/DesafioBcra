using System.Data;
using DesafioBcra.Infrastructure.Options;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DesafioBcra.Infrastructure.Persistence;

public sealed class SqliteConnectionFactory(IOptions<DatabaseOptions> databaseOptions) : IDbConnectionFactory
{
    private readonly DatabaseOptions _databaseOptions = databaseOptions.Value;

    public async Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        SqliteConnection connection = new SqliteConnection(_databaseOptions.ConnectionString)
        {
            DefaultTimeout = _databaseOptions.CommandTimeoutSeconds
        };

        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}