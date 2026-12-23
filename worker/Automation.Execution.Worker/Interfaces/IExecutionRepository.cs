using Automation.Execution.Worker.Models;
using Automation.Execution.Worker.TestRunner;

namespace Automation.Execution.Worker.Interfaces
{
    public interface IExecutionRepository
    {
        /*
         * Keep temporarily for recovery/reconciliation.
         *
         * The RabbitMQ consumer should not use this as its
         * primary execution trigger.
         */
        Task<List<
            Automation.Execution.Worker.Models.Execution>>
            GetPendingExecutionsAsync();

        /*
         * Load the execution referenced by the RabbitMQ
         * ExecutionQueuedMessage.
         */
        Task<
            Automation.Execution.Worker.Models.Execution?>
            GetByIdAsync(
                int executionId);

        /*
         * Atomically changes:
         *
         * Queued -> In Progress
         *
         * Returns false if another consumer already claimed
         * or processed the execution.
         */
        Task<bool> TryMarkInProgressAsync(
            int executionId);

        Task MarkCompletedAsync(
            int executionId);

        Task MarkFailedAsync(
            int executionId);

        /*
         * Creates child Test Suite executions and returns
         * every generated child ExecutionId.
         */
        Task<IReadOnlyList<int>>
            CreateReleaseChildrenAsync(
                int executionId);

        /*
         * Creates child Test Case executions and returns
         * every generated child ExecutionId.
         */
        Task<IReadOnlyList<int>>
            CreateTestSuiteChildrenAsync(
                int executionId);

        /*
         * The EntityId of a Test Case execution should be
         * TestCaseAssignmentId, not the raw TestCaseId.
         *
         * This lets the repository resolve the assignment,
         * environment, primary credential, and additional
         * role credentials.
         */
        Task<TestCaseExecutionData>
            GetTestCaseExecutionDataAsync(
                int testCaseAssignmentId);

        Task SaveExecutionResultAsync(
            int executionId,
            TestExecutionResult result,
            int? executionTestCaseId = null,
            Guid? workflowLeaseToken = null);

        Task EvaluateParentExecutionsAsync();

        Task MarkExpandedAsync(
            int executionId);

        Task<bool> IsExpandedAsync(
            int executionId);

        Task CompleteTestDataPoolReservationsAsync(
            int executionId);

        Task<ReleaseWorkflowModel?> GetReleaseWorkflowAsync(
            int releaseId);

        Task<IReadOnlyList<int>> CreateWorkflowReleaseChildrenAsync(
            int executionId);

        Task<IReadOnlyList<int>> CreateWorkflowTestCaseChildrenAsync(
            int releaseExecutionId,
            int stepOrder);

        Task<IReadOnlyList<WorkflowStepProgressModel>> GetWorkflowProgressAsync(
            int releaseExecutionId);

        Task<IReadOnlyList<WorkflowStepExecutionModel>> GetWorkflowStepExecutionsAsync(
            int releaseExecutionId,
            int releaseWorkflowStepId);

        Task<WorkflowAdvanceResult> AdvanceWorkflowAsync(
            int releaseExecutionId);

        /*
         * Atomically claims pending or expired
         * RabbitMQ dispatch requests.
         */
        Task<IReadOnlyList<ExecutionDispatchModel>>
            ClaimPendingDispatchesAsync(
                int batchSize,
                int leaseSeconds);

        /*
         * Marks a dispatch as Published after
         * successful RabbitMQ publisher confirmation.
         */
        Task MarkDispatchPublishedAsync(
            int executionDispatchId,
            Guid leaseToken);

        /*
         * Releases a failed publication attempt
         * back to Pending for retry.
         */
        Task ReleaseDispatchAsync(
            int executionDispatchId,
            Guid leaseToken,
            string? lastError);

        Task<int?> GetWorkflowReleaseExecutionIdAsync(
            int testCaseExecutionId);

        Task FinalizeWorkflowAsync(
            int releaseExecutionId,
            string workflowState,
            Guid workflowLeaseToken);

        Task<IReadOnlyList<int>> GetActiveWorkflowReleaseExecutionIdsAsync();

        /*
         * Register active Workflow Release executions
         * that do not have recovery records.
         */
        Task RegisterActiveWorkflowRecoveriesAsync();

        /*
         * Atomically claim eligible recovery attempts.
         */
        Task<IReadOnlyList<ExecutionWorkflowRecoveryModel>>
            ClaimPendingWorkflowRecoveriesAsync(
                int batchSize,
                int leaseSeconds,
                int maxAttempts);

        /*
         * Mark a recovery attempt successful.
         */
        Task MarkWorkflowRecoverySucceededAsync(
            int executionWorkflowRecoveryId,
            Guid leaseToken);

        /*
         * Record a failed recovery attempt.
         *
         * SQL calculates retry backoff and determines
         * whether automatic recovery should stop.
         */
        Task<WorkflowRecoveryFailureResult>
            RecordWorkflowRecoveryFailureAsync(
                int executionWorkflowRecoveryId,
                Guid leaseToken,
                string lastError,
                bool isPermanent,
                int maxAttempts);

        /*
         * Mark exhausted, expired recovery leases Failed.
         */
        Task ExpireExhaustedWorkflowRecoveriesAsync(
            int maxAttempts);

        Task<int?> CreateWorkflowReportRequestAsync(
            int releaseExecutionId);

        Task<bool> TryMarkTestCaseInProgressAsync(
            int executionTestCaseId,
            Guid? workflowLeaseToken = null);

        Task<bool> CompleteExecutionTestCaseAsync(
            int executionTestCaseId,
            int executionStatusId,
            Guid? modifiedBy = null,
            Guid? workflowLeaseToken = null);

        Task<RootExecutionCompletionResult> EvaluateRootCompletionAsync(
            int executionId,
            Guid? modifiedBy = null);

        Task<IReadOnlyList<ExecutionTestCaseModel>> GetExecutionTestCasesAsync(int executionId);

        Task<WorkflowLeaseModel?> TryAcquireWorkflowLeaseAsync(
            int releaseExecutionId,
            int leaseSeconds = 120);

        Task<bool> RenewWorkflowLeaseAsync(
            int releaseExecutionId,
            Guid leaseToken,
            int leaseSeconds = 120);

        Task<bool> ReleaseWorkflowLeaseAsync(
            int releaseExecutionId,
            Guid leaseToken);

        Task<bool> DeferWorkflowRecoveryAsync(
            int executionWorkflowRecoveryId,
            Guid leaseToken,
            int delaySeconds = 30);
    }
}