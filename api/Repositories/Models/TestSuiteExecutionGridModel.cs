namespace AutomationAPI.Repositories.Models
{
    public class TestSuiteExecutionGridModel
    {
        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public int ReleaseId { get; set; }

        public string ReleaseName { get; set; } = string.Empty;

        public string ReleaseVersion { get; set; } = string.Empty;

        public string ReleaseLifecycle { get; set; } = string.Empty;

        public int EnvironmentId { get; set; }

        public int TestCaseCount { get; set; }

        public int AssignedToMeCount { get; set; }
    }

    public class TestSuiteExecutionInfoModel
    {
        public int TestSuiteId { get; set; }

        public int ReleaseId { get; set; }

        public int EnvironmentId { get; set; }

        public string ReleaseLifecycle { get; set; } = string.Empty;
    }

    public class TestSuiteRunNowRequest
    {
        public int TestSuiteId { get; set; }

        public int ReleaseId { get; set; }

        public string Browser { get; set; } = string.Empty;
    }
}