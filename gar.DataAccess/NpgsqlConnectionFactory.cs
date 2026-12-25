using System;
using System.Data;
using Npgsql;
using Microsoft.Extensions.Options;

namespace gar.DataAccess;

public class NpgsqlConnectionFactory : IDbConnectionFactory
{
    private readonly string connectionString;

    public NpgsqlConnectionFactory(IOptions<DatabaseOptions> databaseOptions)
    {
        this.connectionString = databaseOptions.Value.ConnectionString;
    }

    public async Task<NpgsqlConnection> CreateConnectionAsync(CancellationToken ct = default)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        return connection;
    }
}
