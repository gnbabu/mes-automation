namespace Automation.Execution.Worker.Models
{
    public class WorkflowStepExecutionModel
    {
        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int TestCaseId { get; set; }

        public int ReleaseWorkflowStepId { get; set; }

        public int ExecutionOrder { get; set; }

        public int ExecutionStatusId { get; set; }

        public string ExecutionStatusName { get; set; }
            = string.Empty;
    }
}