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
            TestExecutionResult result,
            int? executionTestCaseId = null,
            Guid? workflowLeaseToken = null)
        {
            using var connection = CreateConnection();

            var statusId =
                result.Status switch
                {
                    "Passed" => (int)ExecutionStatus.Completed,
                    "Completed" => (int)ExecutionStatus.Completed,
                    _ => (int)ExecutionStatus.Failed
                };

            await connection.ExecuteAsync(
                "aut.usp_ExecutionResult_Insert",
                new
                {
                    ExecutionId = executionId,
                    ExecutionTestCaseId = executionTestCaseId,
                    ExecutionStatusId = statusId,
                    DurationSeconds = result.DurationSeconds,
                    StartTime = result.StartTime,
                    EndTime = result.EndTime,
                    ErrorMessage = result.ErrorMessage,
                    WorkflowLeaseToken = workflowLeaseToken
                },
                commandType: CommandType.StoredProcedure);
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

        public async Task CompleteTestDataPoolReservationsAsync(
            int executionId)
        {
            if (executionId <= 0)
            {
                throw new ArgumentException(
                    "ExecutionId must be greater than zero.",
                    nameof(executionId));
            }

            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_TestDataPoolReservationComplete",
                new
                {
                    ExecutionId = executionId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ReleaseWorkflowModel?> GetReleaseWorkflowAsync(int releaseId)
        {
            using var connection = CreateConnection();

            using var multi = await connection.QueryMultipleAsync(
                "aut.usp_ReleaseWorkflow_GetByReleaseId",
                new
                {
                    ReleaseId = releaseId
                },
                commandType: CommandType.StoredProcedure);

            // Result Set 1: Workflow configuration
            var workflow = await multi
                .ReadFirstOrDefaultAsync<ReleaseWorkflowModel>();

            if (workflow == null)
            {
                return null;
            }

            // Result Set 2: Steps and Test Cases
            var stepRows = (await multi
                .ReadAsync<WorkflowStepRow>())
                .ToList();

            // Result Set 3: Notification
            var notification = await multi
                .ReadFirstOrDefaultAsync<WorkflowNotificationRow>();

            // Result Set 4: Step Test Suites
            var suiteRows = (await multi
                .ReadAsync<WorkflowStepSuiteRow>())
                .ToList();

            var steps = new Dictionary<int, ReleaseWorkflowStepModel>();

            foreach (var row in stepRows)
            {
                if (!steps.TryGetValue(row.StepId, out var step))
                {
                    step = new ReleaseWorkflowStepModel
                    {
                        StepId = row.StepId,
                        StepOrder = row.StepOrder,
                        StepName = row.StepName,
                        StepType = row.StepType,
                        ExecutionMode = row.ExecutionMode,
                        FailureBehavior = row.FailureBehavior
                    };

                    steps.Add(row.StepId, step);
                }

                if (row.TestCaseId.HasValue &&
                    !step.TestCaseIds.Contains(row.TestCaseId.Value))
                {
                    step.TestCaseIds.Add(row.TestCaseId.Value);
                }
            }

            foreach (var row in suiteRows)
            {
                if (steps.TryGetValue(row.StepId, out var step))
                {
                    if (!step.TestSuiteIds.Contains(row.TestSuiteId))
                    {
                        step.TestSuiteIds.Add(row.TestSuiteId);
                    }
                }
            }

            workflow.Steps = steps.Values
                .OrderBy(x => x.StepOrder)
                .ToList();

            if (notification != null)
            {
                workflow.Notification = new ReleaseWorkflowNotificationModel
                {
                    IsEnabled = notification.IsEnabled,

                    RecipientEmails =
                        System.Text.Json.JsonSerializer
                            .Deserialize<List<string>>(
                                notification.RecipientEmails ?? "[]"
                            ) ?? [],

                    IncludeTestResults =
                        notification.IncludeTestResults,

                    IncludeExecutionLogs =
                        notification.IncludeExecutionLogs,

                    SendOnCompletion =
                        notification.SendOnCompletion
                };
            }

            return workflow;
        }

        public async Task<IReadOnlyList<int>> CreateWorkflowReleaseChildrenAsync(
            int executionId)
        {
            using var connection = CreateConnection();

            var childExecutionIds =
                await connection.QueryAsync<int>(
                    "aut.usp_Execution_CreateWorkflowReleaseChildren",
                    new
                    {
                        ExecutionId = executionId,
                        CreatedBy = Guid.Empty
                    },
                    commandType: CommandType.StoredProcedure);

            return childExecutionIds
                .Distinct()
                .ToList();
        }

        public async Task<IReadOnlyList<int>> CreateWorkflowTestCaseChildrenAsync(
            int releaseExecutionId,
            int stepOrder)
        {
            using var connection = CreateConnection();

            var childExecutionIds =
                await connection.QueryAsync<int>(
                    "aut.usp_Execution_CreateWorkflowTestCaseChildren",
                    new
                    {
                        ReleaseExecutionId = releaseExecutionId,
                        StepOrder = stepOrder,
                        CreatedBy = Guid.Empty
                    },
                    commandType: CommandType.StoredProcedure);

            return childExecutionIds
                .Distinct()
                .ToList();
        }

        public async Task<IReadOnlyList<WorkflowStepProgressModel>> GetWorkflowProgressAsync(
            int releaseExecutionId)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            using var connection = CreateConnection();

            var progress = await connection
                .QueryAsync<WorkflowStepProgressModel>(
                    "aut.usp_Execution_WorkflowGetProgress",
                    new
                    {
                        ReleaseExecutionId = releaseExecutionId
                    },
                    commandType: CommandType.StoredProcedure);

            return progress
                .OrderBy(x => x.StepOrder)
                .ToList();
        }

        public async Task<IReadOnlyList<WorkflowStepExecutionModel>> GetWorkflowStepExecutionsAsync(
            int releaseExecutionId,
            int releaseWorkflowStepId)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            if (releaseWorkflowStepId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseWorkflowStepId));
            }

            using var connection = CreateConnection();

            var executions = await connection
                .QueryAsync<WorkflowStepExecutionModel>(
                    "aut.usp_Execution_WorkflowGetStepExecutions",
                    new
                    {
                        ReleaseExecutionId = releaseExecutionId,
                        ReleaseWorkflowStepId = releaseWorkflowStepId
                    },
                    commandType: CommandType.StoredProcedure);

            return executions
                .OrderBy(x => x.ExecutionOrder)
                .ThenBy(x => x.ExecutionId)
                .ToList();
        }

        public async Task<WorkflowAdvanceResult> AdvanceWorkflowAsync(
            int releaseExecutionId)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            using var connection = CreateConnection();

            using var multi =
                await connection.QueryMultipleAsync(
                    "aut.usp_Execution_WorkflowAdvance",
                    new
                    {
                        ReleaseExecutionId = releaseExecutionId,
                        CreatedBy = Guid.Empty
                    },
                    commandType: CommandType.StoredProcedure);

            var result =
                await multi.ReadFirstOrDefaultAsync<WorkflowAdvanceResult>();

            if (result == null)
            {
                throw new InvalidOperationException(
                    $"WorkflowAdvance returned no result. " +
                    $"ReleaseExecutionId={releaseExecutionId}");
            }

            var eligibleTestCaseIds =
                await multi.ReadAsync<int>();

            result.EligibleExecutionTestCaseIds =
                eligibleTestCaseIds
                    .Distinct()
                    .ToList();

            return result;
        }

        public async Task<IReadOnlyList<ExecutionDispatchModel>> ClaimPendingDispatchesAsync(
            int batchSize,
            int leaseSeconds)
        {
            if (batchSize < 1 || batchSize > 100)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(batchSize),
                    "Batch size must be between 1 and 100.");
            }

            if (leaseSeconds < 30 || leaseSeconds > 600)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(leaseSeconds),
                    "Lease duration must be between 30 and 600 seconds.");
            }

            using var connection = CreateConnection();

            var dispatches =
                await connection.QueryAsync<ExecutionDispatchModel>(
                    "aut.usp_ExecutionDispatch_ClaimPending",
                    new
                    {
                        BatchSize = batchSize,
                        LeaseSeconds = leaseSeconds
                    },
                    commandType: CommandType.StoredProcedure);

            return dispatches.ToList();
        }

        public async Task MarkDispatchPublishedAsync(
            int executionDispatchId,
            Guid leaseToken)
        {
            if (executionDispatchId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executionDispatchId));
            }

            if (leaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid lease token is required.",
                    nameof(leaseToken));
            }

            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_ExecutionDispatch_MarkPublished",
                new
                {
                    ExecutionDispatchId = executionDispatchId,
                    LeaseToken = leaseToken
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task ReleaseDispatchAsync(
            int executionDispatchId,
            Guid leaseToken,
            string? lastError)
        {
            if (executionDispatchId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executionDispatchId));
            }

            if (leaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid lease token is required.",
                    nameof(leaseToken));
            }

            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_ExecutionDispatch_Release",
                new
                {
                    ExecutionDispatchId = executionDispatchId,
                    LeaseToken = leaseToken,
                    LastError = lastError
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int?> GetWorkflowReleaseExecutionIdAsync(
            int testCaseExecutionId)
        {
            if (testCaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(testCaseExecutionId));
            }

            using var connection = CreateConnection();

            return await connection.QueryFirstOrDefaultAsync<int?>(
                "aut.usp_Execution_GetWorkflowReleaseExecutionId",
                new
                {
                    TestCaseExecutionId = testCaseExecutionId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task FinalizeWorkflowAsync(
            int releaseExecutionId,
            string workflowState,
            Guid workflowLeaseToken)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            if (workflowLeaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid workflow lease token is required.",
                    nameof(workflowLeaseToken));
            }

            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_Execution_WorkflowFinalize",
                new
                {
                    ReleaseExecutionId = releaseExecutionId,
                    WorkflowState = workflowState,
                    ModifiedBy = Guid.Empty,
                    WorkflowLeaseToken = workflowLeaseToken
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<int>> GetActiveWorkflowReleaseExecutionIdsAsync()
        {
            using var connection = CreateConnection();

            var executionIds =
                await connection.QueryAsync<int>(
                    "aut.usp_Execution_WorkflowGetActive",
                    commandType: CommandType.StoredProcedure);

            return executionIds
                .Distinct()
                .ToList();
        }

        /*
 * Register active Workflow Release executions
 * that do not already have recovery records.
 */
        public async Task RegisterActiveWorkflowRecoveriesAsync()
        {
            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_ExecutionWorkflowRecovery_RegisterActive",
                commandType: CommandType.StoredProcedure);
        }


        /*
         * Atomically claim eligible Workflow Recovery attempts.
         *
         * SQL assigns a unique lease token and increments
         * the recovery attempt count.
         */
        public async Task<IReadOnlyList<ExecutionWorkflowRecoveryModel>>
            ClaimPendingWorkflowRecoveriesAsync(
                int batchSize,
                int leaseSeconds,
                int maxAttempts)
        {
            if (batchSize < 1 || batchSize > 100)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(batchSize),
                    "BatchSize must be between 1 and 100.");
            }

            if (leaseSeconds < 30 || leaseSeconds > 600)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(leaseSeconds),
                    "LeaseSeconds must be between 30 and 600.");
            }

            if (maxAttempts < 1 || maxAttempts > 20)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxAttempts),
                    "MaxAttempts must be between 1 and 20.");
            }

            using var connection = CreateConnection();

            var recoveries =
                await connection.QueryAsync<ExecutionWorkflowRecoveryModel>(
                    "aut.usp_ExecutionWorkflowRecovery_ClaimPending",
                    new
                    {
                        BatchSize = batchSize,
                        LeaseSeconds = leaseSeconds,
                        MaxAttempts = maxAttempts
                    },
                    commandType: CommandType.StoredProcedure);

            return recoveries.ToList();
        }


        /*
         * Mark a Workflow Recovery attempt successful.
         *
         * Only the current lease owner can update the record.
         */
        public async Task MarkWorkflowRecoverySucceededAsync(
            int executionWorkflowRecoveryId,
            Guid leaseToken)
        {
            if (executionWorkflowRecoveryId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executionWorkflowRecoveryId));
            }

            if (leaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid lease token is required.",
                    nameof(leaseToken));
            }

            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_ExecutionWorkflowRecovery_MarkRecovered",
                new
                {
                    ExecutionWorkflowRecoveryId =
                        executionWorkflowRecoveryId,

                    LeaseToken = leaseToken
                },
                commandType: CommandType.StoredProcedure);
        }


        /*
         * Record a failed Workflow Recovery attempt.
         *
         * SQL determines:
         * - Whether the failure is permanent
         * - Whether maximum attempts were reached
         * - Whether another retry is allowed
         * - The next retry delay
         */
        public async Task<WorkflowRecoveryFailureResult>
            RecordWorkflowRecoveryFailureAsync(
                int executionWorkflowRecoveryId,
                Guid leaseToken,
                string lastError,
                bool isPermanent,
                int maxAttempts)
        {
            if (executionWorkflowRecoveryId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executionWorkflowRecoveryId));
            }

            if (leaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid lease token is required.",
                    nameof(leaseToken));
            }

            if (maxAttempts < 1 || maxAttempts > 20)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxAttempts),
                    "MaxAttempts must be between 1 and 20.");
            }

            using var connection = CreateConnection();

            return await connection.QuerySingleAsync<WorkflowRecoveryFailureResult>(
                "aut.usp_ExecutionWorkflowRecovery_RecordFailure",
                new
                {
                    ExecutionWorkflowRecoveryId =
                        executionWorkflowRecoveryId,

                    LeaseToken = leaseToken,

                    LastError = lastError,

                    IsPermanent = isPermanent,

                    MaxAttempts = maxAttempts
                },
                commandType: CommandType.StoredProcedure);
        }


        /*
         * Expire recovery attempts that exhausted
         * their maximum retry count and whose
         * recovery leases have expired.
         */
        public async Task ExpireExhaustedWorkflowRecoveriesAsync(
            int maxAttempts)
        {
            if (maxAttempts < 1 || maxAttempts > 20)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxAttempts),
                    "MaxAttempts must be between 1 and 20.");
            }

            using var connection = CreateConnection();

            await connection.ExecuteAsync(
                "aut.usp_ExecutionWorkflowRecovery_ExpireExhausted",
                new
                {
                    MaxAttempts = maxAttempts
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int?> CreateWorkflowReportRequestAsync(
            int releaseExecutionId)
        {
            using var connection =
                CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<int?>(
                "aut.usp_WorkflowReportQueue_Create",
                new
                {
                    ExecutionId = releaseExecutionId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> TryMarkTestCaseInProgressAsync(
            int executionTestCaseId,
            Guid? workflowLeaseToken = null)
        {
            if (executionTestCaseId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executionTestCaseId));
            }

            using var connection = CreateConnection();

            return await connection.QuerySingleAsync<bool>(
                "aut.usp_ExecutionTestCase_TryMarkInProgress",
                new
                {
                    ExecutionTestCaseId = executionTestCaseId,
                    WorkflowLeaseToken = workflowLeaseToken
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> CompleteExecutionTestCaseAsync(
            int executionTestCaseId,
            int executionStatusId,
            Guid? modifiedBy = null,
            Guid? workflowLeaseToken = null)
        {
            using var connection = CreateConnection();

            return await connection.QuerySingleAsync<bool>(
                "aut.usp_ExecutionTestCase_Complete",
                new
                {
                    ExecutionTestCaseId = executionTestCaseId,
                    ExecutionStatusId = executionStatusId,
                    ModifiedBy = modifiedBy,
                    WorkflowLeaseToken = workflowLeaseToken
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<RootExecutionCompletionResult> EvaluateRootCompletionAsync(
            int executionId,
            Guid? modifiedBy = null)
        {
            using var connection = new SqlConnection(
                _connectionString);

            var result =
                await connection.QuerySingleAsync<
                    RootExecutionCompletionResult>(
                    "aut.usp_Execution_EvaluateRootCompletion",
                    new
                    {
                        ExecutionId = executionId,
                        ModifiedBy = modifiedBy
                    },
                    commandType: CommandType.StoredProcedure);

            return result;
        }

        public async Task<IReadOnlyList<ExecutionTestCaseModel>> GetExecutionTestCasesAsync(int executionId)
        {
            if (executionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executionId),
                    "ExecutionId must be greater than zero.");
            }

            using var connection = CreateConnection();

            var testCases =
                await connection.QueryAsync<ExecutionTestCaseModel>(
                    "aut.usp_ExecutionTestCase_GetByExecutionId",
                    new
                    {
                        ExecutionId = executionId
                    },
                    commandType: CommandType.StoredProcedure);

            return testCases.ToList();
        }

        public async Task<WorkflowLeaseModel?> TryAcquireWorkflowLeaseAsync(
            int releaseExecutionId,
            int leaseSeconds = 120)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            using var connection = CreateConnection();

            return await connection.QuerySingleOrDefaultAsync<WorkflowLeaseModel>(
                "aut.usp_Execution_WorkflowTryAcquireLease",
                new
                {
                    ReleaseExecutionId = releaseExecutionId,
                    LeaseSeconds = leaseSeconds
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> RenewWorkflowLeaseAsync(
            int releaseExecutionId,
            Guid leaseToken,
            int leaseSeconds = 120)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            if (leaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid lease token is required.",
                    nameof(leaseToken));
            }

            using var connection = CreateConnection();

            return await connection.QuerySingleAsync<bool>(
                "aut.usp_Execution_WorkflowRenewLease",
                new
                {
                    ReleaseExecutionId = releaseExecutionId,
                    LeaseToken = leaseToken,
                    LeaseSeconds = leaseSeconds
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> ReleaseWorkflowLeaseAsync(
            int releaseExecutionId,
            Guid leaseToken)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            if (leaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid lease token is required.",
                    nameof(leaseToken));
            }

            using var connection = CreateConnection();

            return await connection.QuerySingleAsync<bool>(
                "aut.usp_Execution_WorkflowReleaseLease",
                new
                {
                    ReleaseExecutionId = releaseExecutionId,
                    LeaseToken = leaseToken
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> DeferWorkflowRecoveryAsync(
            int executionWorkflowRecoveryId,
            Guid leaseToken,
            int delaySeconds = 30)
        {
            if (executionWorkflowRecoveryId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executionWorkflowRecoveryId));
            }

            if (leaseToken == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid lease token is required.",
                    nameof(leaseToken));
            }

            using var connection = CreateConnection();

            return await connection.QuerySingleAsync<bool>(
                "aut.usp_ExecutionWorkflowRecovery_Defer",
                new
                {
                    ExecutionWorkflowRecoveryId =
                        executionWorkflowRecoveryId,

                    LeaseToken = leaseToken,

                    DelaySeconds = delaySeconds
                },
                commandType: CommandType.StoredProcedure);
        }

    }
}