using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Automation.Notification.Worker.Repositories
{
    public sealed class SqlWorkflowReportRepository
        : IWorkflowReportRepository
    {
        private readonly string _connectionString;

        public SqlWorkflowReportRepository(
            IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString(
                    "DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection is not configured.");
        }

        private SqlConnection CreateConnection()
        {
            return new SqlConnection(
                _connectionString);
        }

        public async Task<WorkflowReportQueueModel?>
            ClaimAsync(
                int workflowReportQueueId,
                int leaseSeconds = 120,
                int maxAttempts = 5,
                CancellationToken cancellationToken = default)
        {
            using var connection =
                CreateConnection();

            return await connection
                .QuerySingleOrDefaultAsync<
                    WorkflowReportQueueModel>(
                    new CommandDefinition(
                        "aut.usp_WorkflowReportQueue_Claim",
                        new
                        {
                            WorkflowReportQueueId =
                                workflowReportQueueId,

                            LeaseSeconds =
                                leaseSeconds,

                            MaxAttempts =
                                maxAttempts
                        },
                        commandType:
                            CommandType.StoredProcedure,
                        cancellationToken:
                            cancellationToken));
        }

        public async Task MarkCompletedAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            int emailNotificationQueueId,
            CancellationToken cancellationToken = default)
        {
            using var connection =
                CreateConnection();

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "aut.usp_WorkflowReportQueue_MarkCompleted",
                    new
                    {
                        WorkflowReportQueueId =
                            workflowReportQueueId,

                        LeaseToken =
                            leaseToken,

                        EmailNotificationQueueId =
                            emailNotificationQueueId
                    },
                    commandType:
                        CommandType.StoredProcedure,
                    cancellationToken:
                        cancellationToken));
        }

        public async Task MarkRetryAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            string error,
            int maxAttempts = 5,
            CancellationToken cancellationToken = default)
        {
            using var connection =
                CreateConnection();

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "aut.usp_WorkflowReportQueue_MarkRetry",
                    new
                    {
                        WorkflowReportQueueId =
                            workflowReportQueueId,

                        LeaseToken =
                            leaseToken,

                        MaxAttempts =
                            maxAttempts,

                        LastError =
                            error
                    },
                    commandType:
                        CommandType.StoredProcedure,
                    cancellationToken:
                        cancellationToken));
        }

        public async Task<int> CreateEmailNotificationAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            Dictionary<string, string> templateData,
            CancellationToken cancellationToken = default)
        {
            using var connection = CreateConnection();

            var payloadJson =
                System.Text.Json.JsonSerializer.Serialize(
                    templateData);

            return await connection.QuerySingleAsync<int>(
                new CommandDefinition(
                    "aut.usp_WorkflowReportQueue_CreateEmailNotification",
                    new
                    {
                        WorkflowReportQueueId =
                            workflowReportQueueId,

                        LeaseToken =
                            leaseToken,

                        PayloadJson =
                            payloadJson
                    },
                    commandType:
                        CommandType.StoredProcedure,
                    cancellationToken:
                        cancellationToken));
        }

        public async Task<WorkflowExecutionReportData> GetExecutionDataAsync(
            int executionId,
            bool includeTestResults,
            bool includeExecutionLogs,
            CancellationToken cancellationToken = default)
        {
            using var connection = CreateConnection();

            using var results = await connection.QueryMultipleAsync(
                new CommandDefinition(
                    "aut.usp_WorkflowReport_GetExecutionData",
                    new
                    {
                        ExecutionId = executionId,
                        IncludeTestResults = includeTestResults,
                        IncludeExecutionLogs = includeExecutionLogs
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            var executions =
                (await results.ReadAsync<WorkflowExecutionRow>())
                .ToList();

            var executionResults =
                (await results.ReadAsync<WorkflowExecutionResultRow>())
                .ToList();

            var logs =
                (await results.ReadAsync<WorkflowExecutionLogRow>())
                .ToList();

            return new WorkflowExecutionReportData
            {
                Executions = executions,
                Results = executionResults,
                Logs = logs
            };
        }

        public async Task SaveDocumentAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            int documentId,
            CancellationToken cancellationToken = default)
        {
            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "aut.usp_WorkflowReportQueue_SaveDocument",
                    new
                    {
                        WorkflowReportQueueId = workflowReportQueueId,
                        LeaseToken = leaseToken,
                        DocumentId = documentId
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }

        public async Task<int?> GetDocumentByStoragePathAsync(
            string storagePath,
            string bucketName,
            CancellationToken cancellationToken = default)
        {
            using var connection = CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<int?>(
                new CommandDefinition(
                    "aut.usp_WorkflowReport_GetDocumentByStoragePath",
                    new
                    {
                        StoragePath = storagePath,
                        BucketName = bucketName
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }

        public async Task RenewLeaseAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            int leaseSeconds = 120,
            CancellationToken cancellationToken = default)
        {
            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "aut.usp_WorkflowReportQueue_RenewLease",
                    new
                    {
                        WorkflowReportQueueId =
                            workflowReportQueueId,

                        LeaseToken =
                            leaseToken,

                        LeaseSeconds =
                            leaseSeconds
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }

        public async Task<IReadOnlyList<WorkflowReportPublishCandidate>> GetPendingForPublishAsync(
            int batchSize = 25,
            CancellationToken cancellationToken = default)
        {
            using var connection = CreateConnection();

            var results =
                await connection.QueryAsync<WorkflowReportPublishCandidate>(
                    new CommandDefinition(
                        "aut.usp_WorkflowReportQueue_GetPendingForPublish",
                        new
                        {
                            BatchSize = batchSize
                        },
                        commandType: CommandType.StoredProcedure,
                        cancellationToken: cancellationToken));

            return results.ToList();
        }
    }
}