using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace Automation.Execution.Worker.Helpers
{
    public class SqlDataAccessHelper
    {
        private readonly string _connectionString;

        public SqlDataAccessHelper(
            IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

        public async Task<IEnumerable<T>> ExecuteReaderAsync<T>(
            string storedProcedure,
            SqlParameter[]? parameters,
            Func<SqlDataReader, T> mapper)
        {
            var results = new List<T>();

            await using var connection =
                new SqlConnection(_connectionString);

            await using var command =
                new SqlCommand(
                    storedProcedure,
                    connection);

            command.CommandType =
                CommandType.StoredProcedure;

            if (parameters != null)
            {
                command.Parameters.AddRange(parameters);
            }

            await connection.OpenAsync();

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                results.Add(
                    mapper(reader));
            }

            return results;
        }

        public async Task<int> ExecuteNonQueryAsync(
            string storedProcedure,
            SqlParameter[]? parameters = null)
        {
            await using var connection =
                new SqlConnection(_connectionString);

            await using var command =
                new SqlCommand(
                    storedProcedure,
                    connection);

            command.CommandType =
                CommandType.StoredProcedure;

            if (parameters != null)
            {
                command.Parameters.AddRange(parameters);
            }

            await connection.OpenAsync();

            return await command.ExecuteNonQueryAsync();
        }

        public async Task<T> ExecuteScalarAsync<T>(
            string storedProcedure,
            SqlParameter[]? parameters = null)
        {
            await using var connection =
                new SqlConnection(_connectionString);

            await using var command =
                new SqlCommand(
                    storedProcedure,
                    connection);

            command.CommandType =
                CommandType.StoredProcedure;

            if (parameters != null)
            {
                command.Parameters.AddRange(parameters);
            }

            await connection.OpenAsync();

            var result =
                await command.ExecuteScalarAsync();

            if (result == null ||
                result == DBNull.Value)
            {
                return default!;
            }

            return (T)Convert.ChangeType(
                result,
                typeof(T));
        }
    }
}
