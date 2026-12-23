using Automation.Execution.Worker.Models;

namespace Automation.Execution.Worker.Interfaces
{
    public interface IWorkflowExecutionService
    {
        Task<WorkflowExecutionResult> ExecuteAsync(
            int releaseExecutionId,
            CancellationToken cancellationToken);
    }
}