namespace AutomationAPI.Repositories.Models
{
    public class S3UploadResult
    {
        public string BucketName { get; set; } = string.Empty;

        public string ObjectKey { get; set; } = string.Empty;

        public string ETag { get; set; } = string.Empty;

        public long FileSize { get; set; }

        public string Url { get; set; } = string.Empty;
    }
}
