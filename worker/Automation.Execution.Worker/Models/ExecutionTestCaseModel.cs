namespace Automation.Execution.Worker.Models
{
    public class ExecutionTestCaseModel
    {
        public int ExecutionTestCaseId { get; set; }

        public int ExecutionId { get; set; }

        public int? ExecutionTestSuiteId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int? ReleaseWorkflowStepId { get; set; }

        public int? ExecutionStatusId { get; set; }

        public DateTime? StartedDateTime { get; set; }

        public DateTime? CompletedDateTime { get; set; }
    }
}