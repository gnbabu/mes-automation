namespace AutomationAPI.Repositories.Models
{
    public class ExecutionVideoContentDto
    {
        public int ExecutionVideoId { get; set; }

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int LoginUserId { get; set; }

        public long? TestCaseExecutionLogId { get; set; }

        public string? Caption { get; set; }

        public int DocumentId { get; set; }

        public string OriginalFileName { get; set; } = string.Empty;

        public string StorageProvider { get; set; } = string.Empty;

        public string StoragePath { get; set; } = string.Empty;

        public string BucketName { get; set; } = string.Empty;

        public string? VersionId { get; set; }

        public long FileSizeBytes { get; set; }

        public string ContentType { get; set; } = string.Empty;
    }
}