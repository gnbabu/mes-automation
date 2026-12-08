namespace AutomationAPI.Repositories.Models
{
    public class RequiredLoginMetadataModel
    {
        public int TestCaseAssignmentId { get; set; }

        public int EnvironmentId { get; set; }

        public int ReleaseId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; } = string.Empty;

        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; } = string.Empty;

        public string ActiveLocationPath { get; set; } = string.Empty;

        public string EntryAssembly { get; set; } = string.Empty;

        public string EntryClass { get; set; } = string.Empty;

        public string EntryMethod { get; set; } = string.Empty;
    }
}