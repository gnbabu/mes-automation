namespace Automation.Execution.Worker.Models
{
    public class TestExecutionSettings
    {
        public int PollingIntervalSeconds { get; set; }

        public string ExecutionRootPath { get; set; }
            = string.Empty;

        public string ActiveTestSuitesPath { get; set; }
            = string.Empty;

        public int MaxParallelExecutions { get; set; }

        public int DefaultExecutionTimeoutSeconds { get; set; }

        public string ServiceUserName { get; set; }
            = string.Empty;

        public string ServicePassword { get; set; }
            = string.Empty;
    }
}