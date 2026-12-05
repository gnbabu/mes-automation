namespace Shared.Data.Models
{
    public class DocumentRecord
    {
        public int DocumentId { get; set; }

        public Guid DocumentGuid { get; set; }

        public int DocumentTypeId { get; set; }

        public string OriginalFileName { get; set; } = string.Empty;

        public int ContentTypeId { get; set; }

        public string FileExtension { get; set; } = string.Empty;

        public long FileSizeBytes { get; set; }

        public string StorageProvider { get; set; } = string.Empty;

        public string? BucketName { get; set; }

        public string StoragePath { get; set; } = string.Empty;

        public string? VersionId { get; set; }

        public string Sha256Hash { get; set; } = string.Empty;

        public int UploadStatusId { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedOn { get; set; }

        public Guid CreatedBy { get; set; }

        public DateTime? ModifiedOn { get; set; }

        public Guid? ModifiedBy { get; set; }
    }
}