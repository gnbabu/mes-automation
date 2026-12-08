namespace AutomationAPI.Repositories.Models
{
    public class ExecutionVideoListDto
    {
        public int ExecutionVideoId { get; set; }

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int LoginUserId { get; set; }

        public long? TestCaseExecutionLogId { get; set; }

        public string? Caption { get; set; }

        public int DocumentId { get; set; }

        public string FileName { get; set; } = string.Empty;

        public long FileSizeBytes { get; set; }

        public DateTime CreatedOn { get; set; }
    }
}