using Automation.Notification.Worker.Models;

namespace Automation.Notification.Worker.Interfaces
{
    public interface IWorkflowReportService
    {
        Task<WorkflowReportResult> GenerateAndQueueAsync(
            WorkflowReportQueueModel report,
            CancellationToken cancellationToken = default);
    }
}