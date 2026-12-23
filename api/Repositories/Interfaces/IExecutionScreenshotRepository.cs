using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IExecutionScreenshotRepository
    {
        Task<int> InsertAsync(
            ExecutionScreenshot screenshot);

        Task<IEnumerable<ExecutionScreenshot>>
            GetByExecutionAsync(
                int executionId);

        Task<ExecutionScreenshot?>
            GetByIdAsync(
                int executionScreenshotId);

        Task<bool> ValidateExecutionContextAsync(
            int executionId,
            int testCaseAssignmentId,
            int? executionTestCaseId,
            Guid? workflowLeaseToken,
            long? testCaseExecutionLogId);
    }
}