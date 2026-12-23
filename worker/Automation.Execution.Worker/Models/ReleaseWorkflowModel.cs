namespace Automation.Execution.Worker.Models
{
    public class ReleaseWorkflowModel
    {
        public int ReleaseWorkflowId { get; set; }

        public int ReleaseId { get; set; }

        public bool IsEnabled { get; set; }

        public List<ReleaseWorkflowStepModel> Steps { get; set; } = [];

        public ReleaseWorkflowNotificationModel Notification { get; set; } = new();
    }

    public class ReleaseWorkflowStepModel
    {
        public int StepId { get; set; }

        public int StepOrder { get; set; }

        public string StepName { get; set; } = string.Empty;

        public string StepType { get; set; } = "TestCase";

        public string ExecutionMode { get; set; } = "Sequential";

        public string FailureBehavior { get; set; } = "Continue";

        public List<int> TestSuiteIds { get; set; } = [];

        public List<int> TestCaseIds { get; set; } = [];
    }

    public class ReleaseWorkflowNotificationModel
    {
        public bool IsEnabled { get; set; }

        public List<string> RecipientEmails { get; set; } = [];

        public bool IncludeTestResults { get; set; } = true;

        public bool IncludeExecutionLogs { get; set; }

        public bool SendOnCompletion { get; set; } = true;
    }
}