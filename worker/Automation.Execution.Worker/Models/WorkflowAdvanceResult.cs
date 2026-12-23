namespace Automation.Execution.Worker.Models
{
    public class WorkflowAdvanceResult
    {
        public int ReleaseExecutionId { get; set; }

        public int? ReleaseWorkflowStepId { get; set; }

        public int? StepOrder { get; set; }

        public string WorkflowState { get; set; } = string.Empty;

        public List<int> EligibleExecutionTestCaseIds { get; set; } = new();
    }
}