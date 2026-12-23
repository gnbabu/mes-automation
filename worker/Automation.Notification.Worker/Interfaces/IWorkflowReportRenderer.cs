using Automation.Notification.Worker.Models;

namespace Automation.Notification.Worker.Interfaces
{
    public interface IWorkflowReportRenderer
    {
        Dictionary<string, string> RenderHtml(
            WorkflowExecutionReportData data);
    }
}