namespace Automation.Notification.Worker.Models
{
    public sealed class WorkflowReportPublishCandidate
    {
        public int WorkflowReportQueueId { get; set; }

        public int ExecutionId { get; set; }

        public int AttemptCount { get; set; }

        public string ReportStatus { get; set; } =
            string.Empty;

        public DateTime? NextAttemptDateTime { get; set; }

        public DateTime? LeaseExpiresDateTime { get; set; }
    }
}