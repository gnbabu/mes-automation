using Automation.Notification.Worker.Models;

namespace Automation.Notification.Worker.Interfaces
{
    public interface IWorkflowReportRepository
    {
        Task<WorkflowReportQueueModel?>
            ClaimAsync(
                int workflowReportQueueId,
                int leaseSeconds = 120,
                int maxAttempts = 5,
                CancellationToken cancellationToken = default);

        Task MarkCompletedAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            int emailNotificationQueueId,
            CancellationToken cancellationToken = default);

        Task MarkRetryAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            string error,
            int maxAttempts = 5,
            CancellationToken cancellationToken = default);

        Task<int> CreateEmailNotificationAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            Dictionary<string, string> templateData,
            CancellationToken cancellationToken = default);

        Task<WorkflowExecutionReportData> GetExecutionDataAsync(
            int executionId,
            bool includeTestResults,
            bool includeExecutionLogs,
            CancellationToken cancellationToken = default);

        Task SaveDocumentAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            int documentId,
            CancellationToken cancellationToken = default);

        Task<int?> GetDocumentByStoragePathAsync(
            string storagePath,
            string bucketName,
            CancellationToken cancellationToken = default);

        Task RenewLeaseAsync(
            int workflowReportQueueId,
            Guid leaseToken,
            int leaseSeconds = 120,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<WorkflowReportPublishCandidate>> GetPendingForPublishAsync(
            int batchSize = 25,
            CancellationToken cancellationToken = default);
    }
}