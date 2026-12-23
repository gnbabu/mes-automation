namespace AutomationAPI.Repositories.Models
{
    public class ExecutionScreenshot
    {
        public int ExecutionScreenshotId { get; set; }

        public int ExecutionId { get; set; }

        public int? ExecutionTestCaseId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public Guid? WorkflowLeaseToken { get; set; }

        public long? TestCaseExecutionLogId { get; set; }

        public int DocumentId { get; set; }

        public string? Caption { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedOn { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? LastModifiedOn { get; set; }

        public Guid? LastModifiedBy { get; set; }
    }
}