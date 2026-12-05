namespace AutomationAPI.Repositories.Models
{
    public class CreateDocumentRequest
    {
        public int DocumentTypeId { get; set; }

        public string OriginalFileName { get; set; } = string.Empty;

        public int ContentTypeId { get; set; }

        public string? FileExtension { get; set; }

        public long FileSizeBytes { get; set; }

        public string StorageProvider { get; set; } = string.Empty;

        public string StoragePath { get; set; } = string.Empty;

        public string BucketName { get; set; } = string.Empty;

        public string ObjectKey { get; set; } = string.Empty;

        public string? VersionId { get; set; }

        public string? Sha256Hash { get; set; }

        public int UploadStatusId { get; set; }

        public Guid CreatedBy { get; set; }
    }
}