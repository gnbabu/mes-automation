using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IDbExecutor
    {
        Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param, CancellationToken ct);

        Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param, CancellationToken ct);

        Task<int> ExecuteAsync(string sql, object? param, CancellationToken ct);

        Task<T> ExecuteScalarAsync<T>(string sql, object? param, CancellationToken ct);

        Task WithTransactionAsync(Func<IDbConnection, IDbTransaction, Task> action, CancellationToken ct,
                                  IsolationLevel isolation = IsolationLevel.ReadCommitted);

        Task<IReadOnlyList<T>> QueryProcAsync<T>(string procName, object? param = null, CancellationToken ct = default);

        Task<T?> QuerySingleOrDefaultProcAsync<T>(string procName, object? param = null, CancellationToken ct = default);

        Task<int> ExecuteProcAsync(string procName, object? param = null, CancellationToken ct = default);

        Task<(T1[], T2[])> QueryMultipleProcAsync<T1, T2>(string procName, object? param = null, CancellationToken ct = default);

        Task ExecProcAsync(string procName, object? param, CancellationToken ct);

        Task ExecProcPRAsync(string connName, string procName, object? param, CancellationToken ct);

        Task<IReadOnlyList<T>> QueryTextAsync<T>(
            string sql,
            object? param,
            Func<IDataRecord, T> map,
            CancellationToken ct);

        // Optional convenience
        Task<IReadOnlyList<T>> QueryTextAsync<T>(string sql, object? param, CancellationToken ct);
        Task<DataSet> QueryDataSetProcAsync(string procName, object? param, CancellationToken ct);

    }
}
