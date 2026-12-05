
namespace Automation.TestSuite.Worker.Models
{
    public class TestSuiteManifest
    {
        public string TestSuiteName { get; set; }
            = string.Empty;

        public string Version { get; set; }
            = string.Empty;

        public string Description { get; set; }
            = string.Empty;

        public string EntryAssembly { get; set; }
            = string.Empty;

        public string EntryType { get; set; }
            = string.Empty;

        public string Author { get; set; }
            = string.Empty;

        public List<TestCaseManifest> TestCases { get; set; }
            = new();
    }

    public class TestCaseManifest
    {
        public string TestCaseId { get; set; }
            = string.Empty;

        public string TestCaseName { get; set; }
            = string.Empty;

        public string TestCaseDescription { get; set; }
            = string.Empty;

        public string EntryClass { get; set; }
            = string.Empty;

        public string EntryMethod { get; set; }
            = string.Empty;

        public string FlowName { get; set; }
            = string.Empty;

        public int DisplayOrder { get; set; }

        public int EstimatedDurationSeconds { get; set; }

        public string TestCaseType { get; set; }
            = string.Empty;
    }
}

