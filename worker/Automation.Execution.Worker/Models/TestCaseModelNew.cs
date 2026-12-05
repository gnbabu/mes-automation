using Microsoft.AspNetCore.Http;

namespace AutomationAPI.Repositories.Models
{
    public class TestCaseModelNew
    {
        public int TestCaseId { get; set; }

        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; }
            = string.Empty;

        public string TestCaseName { get; set; }
            = string.Empty;

        public string TestCaseDescription { get; set; }
            = string.Empty;

        public string EntryMethod { get; set; }
            = string.Empty;

        public string Version { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = string.Empty;

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; }

        public int? EstimatedDurationSeconds { get; set; }

        public int TestDataCount { get; set; }

        public int AssignedUserCount { get; set; }

        public DateTime CreatedDateTime { get; set; }

        public Guid CreatedBy { get; set; }

        public int TestCaseCount { get; set; }
    }

    public class TestSuiteUploadRequest
    {
        public IFormFile? File { get; set; }

        public Guid UserGuid { get; set; }

        public string TestSuiteName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public string ReleaseNotes { get; set; } = string.Empty;
    }

    public class ApproveTestSuiteRequest
    {
        public Guid UserGuid { get; set; }
    }

    public class RejectTestSuiteRequest
    {
        public Guid UserGuid { get; set; }
    }

    public class UpdateTestSuiteReleaseNotesRequest
    {
        public string ReleaseNotes { get; set; }
            = string.Empty;
    }
}