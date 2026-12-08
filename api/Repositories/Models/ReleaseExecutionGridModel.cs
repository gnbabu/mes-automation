namespace AutomationAPI.Repositories.Models
{
    public class ReleaseExecutionGridModel
    {
        public int ReleaseId { get; set; }

        public string ReleaseName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public string ReleaseLifecycle { get; set; } = string.Empty;

        public int EnvironmentId { get; set; }

        public int TestSuiteCount { get; set; }

        public int TestCaseCount { get; set; }

        public int AssignedToMeCount { get; set; }
    }
}