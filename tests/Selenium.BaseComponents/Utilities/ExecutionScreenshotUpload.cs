namespace Selenium.BaseComponents.Utilities
{
    public class ExecutionScreenshotUpload
    {
        public int ExecutionId { get; set; }

        public int? ExecutionTestCaseId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public Guid? WorkflowLeaseToken { get; set; }

        public long? TestCaseExecutionLogId { get; set; }

        public string Caption { get; set; } =
            string.Empty;

        public byte[] FileBytes { get; set; } =
            Array.Empty<byte>();

        public string FileName { get; set; } =
            "screenshot.png";

        public string ContentType { get; set; } =
            "image/png";
    }
}