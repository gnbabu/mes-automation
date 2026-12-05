using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Automation.Execution.Worker.TestRunner;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Automation.Execution.Worker.Repositories
{
    public class ExecutionRepository
        : IExecutionRepository
    {
        private readonly string _connectionString;

        public ExecutionRepository(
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

        /*
         * Keep temporarily for recovery/reconciliation.
         *
         * The normal ExecutionWorker flow should now be
         * triggered by RabbitMQ.
         */
        public async Task<List<
            Automation.Execution.Worker.Models.Execution>>
            GetPendingExecutionsAsync()
        {
            using var connection =
                CreateConnection();

            var results =
                await connection.QueryAsync<
                    Automation.Execution.Worker.Models.Execution>(
                    "aut.usp_Execution_GetPending",
                    commandType:
                        CommandType.StoredProcedure);

            return results.ToList();
        }

        public async Task<
            Automation.Execution.Worker.Models.Execution?>
            GetByIdAsync(
                int executionId)
        {
            using var connection =
                CreateConnection();

            return await connection
                .QueryFirstOrDefaultAsync<
                    Automation.Execution.Worker.Models.Execution>(
                    "aut.usp_Execution_GetById",
                    new
                    {
                        ExecutionId =
                            executionId
                    },
                    commandType:
                        CommandType.StoredProcedure);
        }

        /*
         * Atomic execution claim.
         *
         * The stored procedure must update the record only if
         * its current status is Queued and return RowsAffected.
         */
        public async Task<bool>
            TryMarkInProgressAsync(
                int executionId)
        {
            using var connection =
                CreateConnection();

            var rowsAffected =
                await connection.QuerySingleAsync<int>(
                    "aut.usp_Execution_TryStart",
                    new
                    {
                        ExecutionId =
                            executionId,

                        QueuedStatusId =
                            (int)ExecutionStatus.Queued,

                        InProgressStatusId =
                            (int)ExecutionStatus.InProgress,

                        ModifiedBy =
                            Guid.Empty
                    },
                    commandType:
                        CommandType.StoredProcedure);

            return rowsAffected > 0;
        }

        public async Task MarkCompletedAsync(
            int executionId)
        {
            using var connection =
                CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_Execution_Complete",
                new
                {
                    ExecutionId =
                        executionId,

                    CompletedStatusId =
                        (int)ExecutionStatus.Completed,

                    ModifiedBy =
                        Guid.Empty
                },
                commandType:
                    CommandType.StoredProcedure);
        }

        public async Task MarkFailedAsync(
            int executionId)
        {
            using var connection =
                CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_Execution_Fail",
                new
                {
                    ExecutionId =
                        executionId,

                    FailedStatusId =
                        (int)ExecutionStatus.Failed,

                    ModifiedBy =
                        Guid.Empty
                },
                commandType:
                    CommandType.StoredProcedure);
        }

        /*
         * The child-creation procedure must now return one
         * result row per generated child ExecutionId.
         */
        public async Task<IReadOnlyList<int>>
            CreateReleaseChildrenAsync(
                int executionId)
        {
            using var connection =
                CreateConnection();

            var childExecutionIds =
                await connection.QueryAsync<int>(
                    "aut.usp_Execution_CreateReleaseChildren",
                    new
                    {
                        ExecutionId =
                            executionId,

                        CreatedBy =
                            Guid.Empty
                    },
                    commandType:
                        CommandType.StoredProcedure);

            return childExecutionIds
                .Distinct()
                .ToList();
        }

        /*
         * The child-creation procedure must now return one
         * result row per generated child ExecutionId.
         */
        public async Task<IReadOnlyList<int>>
            CreateTestSuiteChildrenAsync(
                int executionId)
        {
            using var connection =
                CreateConnection();

            var childExecutionIds =
                await connection.QueryAsync<int>(
                    "aut.usp_Execution_CreateTestSuiteChildren",
                    new
                    {
                        ExecutionId =
                            executionId,

                        CreatedBy =
                            Guid.Empty
                    },
                    commandType:
                        CommandType.StoredProcedure);

            return childExecutionIds
                .Distinct()
                .ToList();
        }

        /*
         * The Test Case child Execution.EntityId should now
         * contain TestCaseAssignmentId.
         */
        public async Task<TestCaseExecutionData>
            GetTestCaseExecutionDataAsync(
                int testCaseAssignmentId)
        {
            using var connection =
                CreateConnection();

            return await connection
                .QueryFirstAsync<TestCaseExecutionData>(
                    "aut.usp_Execution_GetTestCaseExecutionData",
                    new
                    {
                        TestCaseAssignmentId =
                            testCaseAssignmentId
                    },
                    commandType:
                        CommandType.StoredProcedure);
        }

        public async Task SaveExecutionResultAsync(
            int executionId,
            TestExecutionResult result)
        {
            using var connection =
                CreateConnection();

            var statusId =
                result.Status switch
                {
                    "Passed" =>
                        (int)ExecutionStatus.Completed,

                    "Completed" =>
                        (int)ExecutionStatus.Completed,

                    _ =>
                        (int)ExecutionStatus.Failed
                };

            await connection.ExecuteAsync(
                "aut.usp_ExecutionResult_Insert",
                new
                {
                    ExecutionId =
                        executionId,

                    ExecutionStatusId =
                        statusId,

                    DurationSeconds =
                        result.DurationSeconds,

                    StartTime =
                        result.StartTime,

                    EndTime =
                        result.EndTime,

                    ErrorMessage =
                        result.ErrorMessage
                },
                commandType:
                    CommandType.StoredProcedure);
        }

        public async Task
            EvaluateParentExecutionsAsync()
        {
            using var connection =
                CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_Execution_EvaluateParents",
                commandType:
                    CommandType.StoredProcedure);
        }

        public async Task MarkExpandedAsync(
            int executionId)
        {
            using var connection =
                CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_Execution_MarkExpanded",
                new
                {
                    ExecutionId =
                        executionId
                },
                commandType:
                    CommandType.StoredProcedure);
        }

        public async Task<bool> IsExpandedAsync(
            int executionId)
        {
            using var connection =
                CreateConnection();

            return await connection
                .QueryFirstAsync<bool>(
                    "aut.usp_Execution_IsExpanded",
                    new
                    {
                        ExecutionId =
                            executionId
                    },
                    commandType:
                        CommandType.StoredProcedure);
        }
    }
}