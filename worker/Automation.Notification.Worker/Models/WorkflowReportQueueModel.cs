namespace Automation.Notification.Worker.Models
{
    public sealed class WorkflowReportQueueModel
    {
        public int WorkflowReportQueueId { get; set; }

        public int ExecutionId { get; set; }

        public int ReleaseWorkflowNotificationId { get; set; }

        public string RecipientEmails { get; set; } =
            string.Empty;

        public bool IncludeTestResults { get; set; }

        public bool IncludeExecutionLogs { get; set; }

        public int AttemptCount { get; set; }

        public Guid LeaseToken { get; set; }

        public DateTime LeaseExpiresDateTime { get; set; }

        public int? DocumentId { get; set; }

        public int? EmailNotificationQueueId { get; set; }
    }
}