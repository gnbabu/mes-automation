using Microsoft.AspNetCore.Http;

namespace AutomationAPI.Repositories.Models
{
    public class ExecutionScreenshotUploadRequest
    {
        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public long? TestCaseExecutionLogId { get; set; }

        public string? Caption { get; set; }

        public IFormFile File { get; set; } = null!;

        public int? ExecutionTestCaseId { get; set; }

        public Guid? WorkflowLeaseToken { get; set; }
    }
}