using Automation.Schedule.Worker.Helpers;
using Automation.Schedule.Worker.Interfaces;
using Automation.Schedule.Worker.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Automation.Schedule.Worker.Repositories
{
    public class ExecutionScheduleRepository
        : IExecutionScheduleRepository
    {
        private readonly string _connectionString;

        public ExecutionScheduleRepository(
            IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString(
                    "DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection not configured.");
        }

        private SqlConnection CreateConnection()
        {
            return new SqlConnection(
                _connectionString);
        }

        public async Task<List<ExecutionSchedule>>
            GetDueSchedulesAsync()
        {
            using var connection =
                CreateConnection();

            var schedules =
                await connection.QueryAsync<ExecutionSchedule>(
                    SqlDbConstants.ExecutionScheduleGetDue,
                    commandType:
                        CommandType.StoredProcedure);

            return schedules.ToList();
        }

        public async Task<int> CreateExecutionAsync(
            ExecutionSchedule schedule,
            DateTime scheduledRunDateTime)
        {
            using var connection =
                CreateConnection();

            return await connection.QuerySingleAsync<int>(
                SqlDbConstants.ExecutionScheduleCreateFromSchedule,
                new
                {
                    schedule.ExecutionScheduleId,
                    schedule.ExecutionTypeId,
                    schedule.EntityId,
                    schedule.EnvironmentId,
                    schedule.Browser,

                    ScheduledDateTime =
                        scheduledRunDateTime,

                    RequestedBy =
                        schedule.CreatedBy,

                    CreatedBy =
                        schedule.CreatedBy
                },
                commandType:
                    CommandType.StoredProcedure);
        }

        public async Task UpdateNextRunAsync(
            int executionScheduleId,
            DateTime lastRunDateTime,
            DateTime? nextRunDateTime,
            bool isActive)
        {
            using var connection =
                CreateConnection();

            await connection.ExecuteAsync(
                SqlDbConstants.ExecutionScheduleUpdateNextRun,
                new
                {
                    ExecutionScheduleId =
                        executionScheduleId,

                    LastRunDateTime =
                        lastRunDateTime,

                    NextRunDateTime =
                        nextRunDateTime,

                    IsActive =
                        isActive
                },
                commandType:
                    CommandType.StoredProcedure);
        }
    }
}