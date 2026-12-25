using System;
using System.Data;
using Npgsql;

namespace gar.DataAccess;

public interface IDbConnectionFactory
{
    Task<NpgsqlConnection> CreateConnectionAsync(CancellationToken ct = default);
}
