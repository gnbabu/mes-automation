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
    }
}