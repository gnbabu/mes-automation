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
            TestExecutionResult result);

        Task EvaluateParentExecutionsAsync();

        Task MarkExpandedAsync(
            int executionId);

        Task<bool> IsExpandedAsync(
            int executionId);
    }
}