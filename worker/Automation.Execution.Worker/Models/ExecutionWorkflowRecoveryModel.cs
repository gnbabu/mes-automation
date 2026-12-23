namespace Automation.Execution.Worker.Models
{
    public class ExecutionWorkflowRecoveryModel
    {
        public int ExecutionWorkflowRecoveryId { get; set; }

        public int ExecutionId { get; set; }

        public int AttemptCount { get; set; }

        public Guid LeaseToken { get; set; }

        public DateTime LeaseExpiresDateTime { get; set; }
    }
}