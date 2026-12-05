namespace AutomationAPI.Repositories.Models
{
    public class ReleaseExecutionLogDto
    {
        public long TestCaseExecutionLogId { get; set; }

        public string ReleaseName { get; set; } =
            string.Empty;

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public string TestCaseId { get; set; } =
            string.Empty;

        public string TestCaseDescription { get; set; } =
            string.Empty;

        public string StepName { get; set; } =
            string.Empty;

        public string LogMessage { get; set; } =
            string.Empty;

        public TestCaseLogLevel LogLevel { get; set; }

        public ExecutionStatus ExecutionStatus { get; set; }

        public int? ScreenshotId { get; set; }

        public string? ErrorStackTrace { get; set; }

        public DateTime CreatedOn { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? LastModifiedOn { get; set; }

        public Guid? LastModifiedBy { get; set; }
    }
}