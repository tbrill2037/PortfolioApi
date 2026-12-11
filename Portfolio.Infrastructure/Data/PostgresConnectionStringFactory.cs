
using Npgsql;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Portfolio.Infra.Data.Configuration;

namespace Portfolio.Infra.Data;

public sealed class PostgresConnectionStringFactory(
    IOptions<DatabaseOptions> options,
    IConfiguration configuration)
{
    public string Create()
    {
        if (string.IsNullOrWhiteSpace(options.Value.Server))
        {
            throw new InvalidOperationException(
                "Database server is missing.");
        }

        if (string.IsNullOrWhiteSpace(options.Value.Database))
        {
            throw new InvalidOperationException(
                "Database name is missing.");
        }

        if (string.IsNullOrWhiteSpace(options.Value.UserId))
        {
            throw new InvalidOperationException(
                "Database username is missing.");
        }

        var password = configuration["Database:Password"];

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Database password is missing.");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = options.Value.Server,
            Database = options.Value.Database,
            Username = options.Value.UserId,
            Password = password,
            SslMode = SslMode.Require
        };

        return builder.ConnectionString;
    }
}
