using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Microsoft.Extensions.Logging;

namespace Automation.Notification.Worker.Services
{
    public sealed class WorkflowReportService
        : IWorkflowReportService
    {
        private readonly IWorkflowReportRepository
            _workflowReportRepository;

        private readonly IWorkflowReportRenderer
            _workflowReportRenderer;

        private readonly ILogger<WorkflowReportService>
            _logger;

        public WorkflowReportService(
            IWorkflowReportRepository workflowReportRepository,
            IWorkflowReportRenderer workflowReportRenderer,
            ILogger<WorkflowReportService> logger)
        {
            _workflowReportRepository =
                workflowReportRepository;

            _workflowReportRenderer =
                workflowReportRenderer;

            _logger =
                logger;
        }

        public async Task<WorkflowReportResult>
            GenerateAndQueueAsync(
                WorkflowReportQueueModel report,
                CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(report);

            cancellationToken.ThrowIfCancellationRequested();

            if (report.WorkflowReportQueueId <= 0 ||
                report.ExecutionId <= 0 ||
                report.LeaseToken == Guid.Empty)
            {
                throw new InvalidOperationException(
                    "Workflow report request is invalid.");
            }

            _logger.LogInformation(
                "Workflow report generation started. " +
                "WorkflowReportQueueId={QueueId}, " +
                "ExecutionId={ExecutionId}",
                report.WorkflowReportQueueId,
                report.ExecutionId);

            /*
             * STEP 1:
             * Retrieve actual execution hierarchy,
             * results, and optional logs.
             */
            var executionData =
                await _workflowReportRepository
                    .GetExecutionDataAsync(
                        report.ExecutionId,
                        report.IncludeTestResults,
                        report.IncludeExecutionLogs,
                        cancellationToken);

            if (executionData.Executions.Count == 0)
            {
                throw new InvalidOperationException(
                    $"No execution data found for " +
                    $"ExecutionId={report.ExecutionId}.");
            }

            /*
             * STEP 2:
             * Generate HTML template tokens.
             */
            var templateData =
                _workflowReportRenderer.RenderHtml(
                    executionData);

            /*
             * STEP 3:
             * Create the email notification atomically.

             * The repository method must accept
             * the rendered template payload.
             */
            var emailNotificationQueueId =
                await _workflowReportRepository
                    .CreateEmailNotificationAsync(
                        report.WorkflowReportQueueId,
                        report.LeaseToken,
                        templateData,
                        cancellationToken);

            if (emailNotificationQueueId <= 0)
            {
                throw new InvalidOperationException(
                    "Email notification creation returned an invalid ID.");
            }

            _logger.LogInformation(
                "Workflow report email queued. " +
                "ExecutionId={ExecutionId}, " +
                "EmailNotificationQueueId={EmailQueueId}",
                report.ExecutionId,
                emailNotificationQueueId);

            return new WorkflowReportResult
            {
                EmailNotificationQueueId =
                    emailNotificationQueueId
            };
        }
    }
}
