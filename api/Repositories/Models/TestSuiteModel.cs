namespace AutomationAPI.Repositories.Models
{
    public class TestSuiteModel
    {
        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public bool IsExtracted { get; set; }

        public DateTime CreatedDateTime { get; set; }

        public Guid CreatedBy { get; set; }

        public DateTime? ApprovedDateTime { get; set; }

        public string? ApprovedBy { get; set; }

        public string ReleaseNotes { get; set; } = string.Empty;

        public string? UploadedBy { get; set; }

        public DateTime UploadDate { get; set; }

        public DateTime? ApprovedDate { get; set; }
        public int TestCaseCount { get; set; }
        public int DocumentId { get; set; }
    }

}