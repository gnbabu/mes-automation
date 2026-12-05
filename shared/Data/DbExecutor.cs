using Dapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Options;
using System.Data;

namespace Shared.Data
{
    public sealed class DbExecutor : IDbExecutor
    {
        private readonly IDbConnectionFactory _factory;
        private readonly ILogger<DbExecutor> _log;
        private readonly int _timeoutSeconds;
        private readonly IAsyncPolicy _retry;

        public DbExecutor(IDbConnectionFactory factory,
                          IOptions<DatabaseOptions> opts,
                          ILogger<DbExecutor> log)
        {
            _factory = factory;
            _log = log;
            _timeoutSeconds = opts.Value.CommandTimeoutSeconds;
            _retry = DatabaseRetryPolicies.CreateDefault();
        }

        public async Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                var result = await conn.QueryAsync<T>(new CommandDefinition(sql, param, commandTimeout: _timeoutSeconds, cancellationToken: ct));
                return result.AsList();
            });
        }

        public async Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                return await conn.QuerySingleOrDefaultAsync<T>(
                    new CommandDefinition(sql, param, commandTimeout: _timeoutSeconds, cancellationToken: ct));
            });
        }

        public async Task<int> ExecuteAsync(string sql, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                return await conn.ExecuteAsync(new CommandDefinition(sql, param, commandTimeout: _timeoutSeconds, cancellationToken: ct));
            });
        }

        public async Task<T> ExecuteScalarAsync<T>(string sql, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                return await conn.ExecuteScalarAsync<T>(new CommandDefinition(sql, param, commandTimeout: _timeoutSeconds, cancellationToken: ct));
            });
        }

        public async Task WithTransactionAsync(
            Func<IDbConnection, IDbTransaction, Task> action,
            CancellationToken ct,
            IsolationLevel isolation = IsolationLevel.ReadCommitted)
        {
            await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                using var tx = conn.BeginTransaction(isolation);
                try
                {
                    await action(conn, tx);
                    tx.Commit();
                }
                catch
                {
                    try { tx.Rollback(); } catch { /* swallow rollback errors */ }
                    throw;
                }
            });
        }


        // ===== 🔹 STORED PROC methods =====
        public async Task<IReadOnlyList<T>> QueryProcAsync<T>(string procName, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                var result = await conn.QueryAsync<T>(new CommandDefinition(
                    procName, param, commandType: CommandType.StoredProcedure,
                    commandTimeout: _timeoutSeconds, cancellationToken: ct));
                return result.AsList();
            });
        }

        public async Task<T?> QuerySingleOrDefaultProcAsync<T>(string procName, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                return await conn.QuerySingleOrDefaultAsync<T>(new CommandDefinition(
                    procName, param, commandType: CommandType.StoredProcedure,
                    commandTimeout: _timeoutSeconds, cancellationToken: ct));
            });
        }

        public async Task<int> ExecuteProcAsync(string procName, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                return await conn.ExecuteAsync(new CommandDefinition(
                    procName, param, commandType: CommandType.StoredProcedure,
                    commandTimeout: _timeoutSeconds, cancellationToken: ct));
            });
        }

        // Example for procs returning multiple result sets
        public async Task<(T1[], T2[])> QueryMultipleProcAsync<T1, T2>(
            string procName,
            object? param,
            CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                using var grid = await conn.QueryMultipleAsync(
                    new CommandDefinition(
                        procName,
                        param,
                        commandType: CommandType.StoredProcedure,
                        commandTimeout: _timeoutSeconds,
                        cancellationToken: ct));

                var r1 = (await grid.ReadAsync<T1>()).ToArray();
                var r2 = grid.IsConsumed
                    ? Array.Empty<T2>()
                    : (await grid.ReadAsync<T2>()).ToArray();

                return (r1, r2);
            });
        }

        public async Task ExecProcAsync(string procName, object? param, CancellationToken ct)
        {
            await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                // We don't care about the row count here—just execute
                await conn.ExecuteAsync(new CommandDefinition(
                    procName, param,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: _timeoutSeconds,
                    cancellationToken: ct));
            });
        }

        public async Task ExecProcPRAsync(string connName, string procName, object? param, CancellationToken ct)
        {
            await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct, connName);
                // We don't care about the row count here—just execute
                await conn.ExecuteAsync(new CommandDefinition(
                    procName, param,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: _timeoutSeconds,
                    cancellationToken: ct));
            });
        }

        public async Task<IReadOnlyList<T>> QueryTextAsync<T>(
            string sql,
            object? param,
            Func<IDataRecord, T> map,
            CancellationToken ct)
        {
            if (map is null) throw new ArgumentNullException(nameof(map));

            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);

                // Get an IDataReader asynchronously
                using var reader = await conn.ExecuteReaderAsync(new CommandDefinition(
                    sql, param,
                    commandType: CommandType.Text,
                    commandTimeout: _timeoutSeconds,
                    cancellationToken: ct));

                var list = new List<T>();
                var r = (IDataRecord)reader;

                // Synchronous row iteration for maximum compatibility
                while (reader.Read())
                {
                    ct.ThrowIfCancellationRequested();
                    list.Add(map(r));
                }

                return (IReadOnlyList<T>)list;
            });
        }

        public async Task<IReadOnlyList<T>> QueryTextAsync<T>(string sql, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);
                var result = await conn.QueryAsync<T>(new CommandDefinition(
                    sql, param,
                    commandType: CommandType.Text,
                    commandTimeout: _timeoutSeconds,
                    cancellationToken: ct));
                return result.AsList();
            });
        }

        public async Task<DataSet> QueryDataSetProcAsync(string procName, object? param, CancellationToken ct)
        {
            return await _retry.ExecuteAsync(async () =>
            {
                using var conn = await _factory.CreateOpenConnectionAsync(ct);

                // Build a Dapper CommandDefinition similar to your other helpers
                var cmd = new CommandDefinition(
                    commandText: procName,
                    parameters: param,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: _timeoutSeconds,
                    cancellationToken: ct);

                // Execute and get a data reader
                using var reader = await conn.ExecuteReaderAsync(cmd);

                var ds = new DataSet(procName);

                // Load all result sets into the DataSet
                do
                {
                    var dt = new DataTable();
                    dt.Load(reader); // Loads current result set
                    ds.Tables.Add(dt);
                } while (!reader.IsClosed && reader.NextResult());

                return ds;
            });
        }


    }
}
