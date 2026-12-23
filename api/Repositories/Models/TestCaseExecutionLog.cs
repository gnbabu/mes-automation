namespace AutomationAPI.Repositories.Models
{
    public class TestCaseExecutionLog
    {
        public long? TestCaseExecutionLogId { get; set; }

        public int ExecutionId { get; set; }

        public int? ExecutionTestCaseId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public Guid? WorkflowLeaseToken { get; set; }

        public string StepName { get; set; } =
            string.Empty;

        public string LogMessage { get; set; } =
            string.Empty;

        public TestCaseLogLevel LogLevel { get; set; }

        public ExecutionStatus ExecutionStatus { get; set; }

        public int? ScreenshotId { get; set; }

        public string? ErrorStackTrace { get; set; }

        public DateTime? CreatedOn { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? LastModifiedOn { get; set; }

        public Guid? LastModifiedBy { get; set; }
    }

    public enum TestCaseLogLevel
    {
        Info,
        Pass,
        Warning,
        Fail
    }

    public enum ExecutionStatus
    {
        Queued = 1,
        InProgress = 2,
        Completed = 3,
        Failed = 4,
        Cancelled = 5
    }
}