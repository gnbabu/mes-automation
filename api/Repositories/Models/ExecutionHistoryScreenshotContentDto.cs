namespace AutomationAPI.Repositories.Models
{
    public class ExecutionHistoryScreenshotContentDto
    {
        public int ExecutionScreenshotId { get; set; }

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int DocumentId { get; set; }

        public string OriginalFileName { get; set; } =
            string.Empty;

        public string StoragePath { get; set; } =
            string.Empty;

        public string StorageProvider { get; set; } = string.Empty;

        public string BucketName { get; set; } =
            string.Empty;

        public string? VersionId { get; set; }

        public string? ContentType { get; set; }
    }
}
