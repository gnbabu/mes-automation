namespace Selenium.BaseComponents.Utilities
{
    public class TestResults
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ResultStatus { get; set; }
        public string Duration { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Message { get; set; }
        public string ClassName { get; set; }
        public string QueueId { get; set; }
    }

    public class Screeshots
    {
        public int TestCaseAssignmentId { get; set; }
        public string MethodName { get; set; }
        public List<Byte[]> screenShot { get; set; }
    }
    public class TestScreenshot
    {
        public int ID { get; set; }
        public int TestCaseAssignmentId { get; set; }
        public string Caption { get; set; } = string.Empty;
        public string Screenshot { get; set; } = string.Empty;
        public DateTime TakenAt { get; set; }
    }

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
