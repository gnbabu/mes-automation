namespace AutomationAPI.Repositories.Models
{
    public class DashboardExecutionLog
    {
        public long ExecutionLogId { get; set; }

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public string StepName { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public string LogLevel { get; set; } = string.Empty;

        public string ExecutionStatus { get; set; } = string.Empty;

        public int? ScreenshotId { get; set; }

        public string? ErrorStackTrace { get; set; }

        public DateTime CreatedDateTime { get; set; }
    }
}
