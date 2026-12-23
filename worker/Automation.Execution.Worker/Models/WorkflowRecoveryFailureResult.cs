namespace Automation.Execution.Worker.Models
{
    public class WorkflowRecoveryFailureResult
    {
        public string RecoveryStatus { get; set; }
            = string.Empty;

        public int AttemptCount { get; set; }

        public int? RetryDelaySeconds { get; set; }
    }
}