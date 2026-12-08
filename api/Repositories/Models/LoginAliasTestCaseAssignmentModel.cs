namespace AutomationAPI.Repositories.Models
{
    public class LoginAliasTestCaseAssignmentModel
    {
        public int AssignmentTestCaseId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; }
            = string.Empty;

        public string TestCaseNumber { get; set; }
            = string.Empty;

        public int RequiredLoginCount { get; set; }

        public int AssignedLoginCount { get; set; }

        public int RemainingLoginCount { get; set; }

        public bool IsComplete { get; set; }

        public string AssignmentStatus { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonIgnore]
        public int TestSuiteId { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public string ActiveLocationPath { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonIgnore]
        public string EntryAssembly { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonIgnore]
        public string EntryClass { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonIgnore]
        public string EntryMethod { get; set; } = string.Empty;
    }
}