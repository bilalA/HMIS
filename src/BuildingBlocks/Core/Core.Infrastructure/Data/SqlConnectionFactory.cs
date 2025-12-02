using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Core.Infrastructure.Data;

public sealed class SqlConnectionFactory(IOptions<SqlOptions> options) : ISqlConnectionFactory
{
    private readonly SqlOptions _options = options.Value;

    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return connection;
    }
}
