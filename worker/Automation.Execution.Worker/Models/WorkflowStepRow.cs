namespace Automation.Execution.Worker.Models
{
    public class WorkflowStepRow
    {
        public int StepId { get; set; }

        public int StepOrder { get; set; }

        public string StepName { get; set; } = string.Empty;

        public string StepType { get; set; } = string.Empty;

        public string ExecutionMode { get; set; } = string.Empty;

        public string FailureBehavior { get; set; } = string.Empty;

        public int? TestCaseId { get; set; }

        public int? ExecutionOrder { get; set; }
    }

    public class WorkflowStepSuiteRow
    {
        public int StepId { get; set; }

        public int StepOrder { get; set; }

        public int TestSuiteId { get; set; }
    }

    public class WorkflowNotificationRow
    {
        public bool IsEnabled { get; set; }

        public string? RecipientEmails { get; set; }

        public bool IncludeTestResults { get; set; }

        public bool IncludeExecutionLogs { get; set; }

        public bool SendOnCompletion { get; set; }
    }
}