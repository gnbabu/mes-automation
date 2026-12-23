namespace AutomationAPI.Repositories.Models
{
    public class TestDataPoolConfiguration
    {
        public int TestCaseDataPoolConfigurationId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int EnvironmentId { get; set; }

        public string PoolCode { get; set; } = "";

        public string ScenarioPath { get; set; } = "";

        public bool UseDataPool { get; set; }
    }

    public class TestDataPoolConfigurationSaveRequest
    {
        public int TestCaseAssignmentId { get; set; }

        public int EnvironmentId { get; set; }

        public string PoolCode { get; set; } = "";

        public string ScenarioPath { get; set; } = "";

        public bool UseDataPool { get; set; }
    }
}
