namespace AutomationAPI.Repositories.Models
{
    public class TestSuiteAssignmentModel
    {
        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; }
            = string.Empty;

        public string Version { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = string.Empty;

        public int TestCaseCount { get; set; }
    }
}
