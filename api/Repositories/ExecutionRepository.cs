using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace AutomationAPI.Repositories
{
    public class ExecutionRepository : IExecutionRepository
    {
        private readonly string _connectionString;

        public ExecutionRepository(
            IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection not configured.");
        }

        private SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }

        public async Task<int> CreateAsync(
            CreateExecutionRequest request)
        {
            using var connection =
                CreateConnection();

            return await connection.QuerySingleAsync<int>(
                "aut.usp_Execution_Insert",
                new
                {
                    request.ExecutionTypeId,
                    request.EntityId,
                    request.ParentExecutionId,
                    request.ExecutionStatusId,
                    request.ExecutionModeId,
                    request.EnvironmentId,
                    request.Browser,
                    request.ScheduledDateTime,
                    request.RequestedBy,
                    request.CreatedBy
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}