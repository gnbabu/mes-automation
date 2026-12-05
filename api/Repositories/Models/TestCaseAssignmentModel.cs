namespace AutomationAPI.Repositories.Models
{
    public class TestCaseAssignmentModel
    {
        public int TestCaseId { get; set; }

        public int TestSuiteId { get; set; }

        public string TestCaseName { get; set; }
            = string.Empty;

        public string? TestCaseDescription { get; set; }

        public string EntryMethod { get; set; }
            = string.Empty;

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; }

        public int? EstimatedDurationSeconds { get; set; }

        public int? TestCaseTypeId { get; set; }
        public string TestCaseTypeName { get; set; } = string.Empty;
    }
}