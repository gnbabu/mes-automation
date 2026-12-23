namespace AutomationAPI.Repositories.Models
{
    public class ReleaseWorkflowDto
    {
        public bool IsEnabled { get; set; }

        public List<ReleaseWorkflowStepDto> Steps { get; set; } = [];

        public ReleaseWorkflowNotificationDto Notification { get; set; } = new();
    }

    public class ReleaseWorkflowStepDto
    {
        public int? StepId { get; set; }

        public int StepOrder { get; set; }

        public string StepName { get; set; } = string.Empty;

        public string StepType { get; set; } = "TestCase";

        public List<int> TestCaseIds { get; set; } = [];

        public string ExecutionMode { get; set; } = "Sequential";

        public string FailureBehavior { get; set; } = "Continue";
    }

    public class ReleaseWorkflowNotificationDto
    {
        public bool IsEnabled { get; set; }

        public List<string> RecipientEmails { get; set; } = [];

        public bool IncludeTestResults { get; set; } = true;

        public bool IncludeExecutionLogs { get; set; }

        public bool SendOnCompletion { get; set; } = true;
    }
}