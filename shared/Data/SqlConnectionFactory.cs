using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace Shared.Data
{
    public sealed class SqlConnectionFactory : IDbConnectionFactory
    {
        private readonly DatabaseOptions _databaseOptions;
        private readonly ILogger<SqlConnectionFactory> _logger;

        public SqlConnectionFactory(
            IOptions<DatabaseOptions> databaseOptions,
            ILogger<SqlConnectionFactory> logger)
        {
            _databaseOptions = databaseOptions?.Value ?? throw new ArgumentNullException(nameof(databaseOptions));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            DapperSettings.Initialize();
        }

        public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken ct)
        {
            var connectionString = _databaseOptions.ConnectionString;
            if (_databaseOptions.EnableMars)
            {
                var builder = new SqlConnectionStringBuilder(connectionString)
                {
                    MultipleActiveResultSets = true
                };
                connectionString = builder.ConnectionString;
            }
            var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Opened SQL connection to DataSource = '{DataSource}', Database = '{Database}'", connection.DataSource, connection.Database);
            return connection;
        }

        public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken ct, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                name = _databaseOptions.ConnectionString;
            }

            if (!_databaseOptions.Connections.TryGetValue(name, out var connectionString) ||
                string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"No connection string configured for key '{name}'. " +
                    $"Available keys: [{string.Join(", ", _databaseOptions.Connections.Keys)}]");
            }

            if (_databaseOptions.EnableMars)
            {
                var builder = new SqlConnectionStringBuilder(connectionString)
                {
                    MultipleActiveResultSets = true
                };
                connectionString = builder.ConnectionString;
            }

            var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(ct).ConfigureAwait(false);

            _logger.LogInformation("Opened SQL connection '{ConnectionName}' to DataSource='{DataSource}', Database='{Database}'",
                name, connection.DataSource, connection.Database);

            return connection;
        }
    }
}
