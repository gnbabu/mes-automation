namespace Automation.Notification.Worker.Models
{
    public sealed class WorkflowReportRequestedMessage
    {
        public Guid MessageId { get; set; }

        public int WorkflowReportQueueId { get; set; }

        public int ExecutionId { get; set; }

        public DateTime CreatedDateTime { get; set; }
    }
}