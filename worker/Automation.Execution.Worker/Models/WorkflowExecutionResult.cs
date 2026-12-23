namespace Automation.Execution.Worker.Models
{
    public class WorkflowExecutionResult
    {
        public int ReleaseExecutionId { get; set; }

        public string WorkflowState { get; set; } = string.Empty;

        public bool IsFinalized { get; set; }

        public bool RequiresRecovery { get; set; }

        public int ExecutedTestCaseCount { get; set; }
    }
}