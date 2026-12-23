namespace AutomationAPI.Repositories.Models
{
    public class ExecutionHistoryDetailsDto
    {
        public ExecutionHistoryRunDto? Execution { get; set; }

        public List<ExecutionHistoryTestSuiteDto> TestSuites { get; set; } = new();

        public List<ExecutionHistoryTestCaseDto> TestCases { get; set; } = new();
    }

    public class ExecutionHistoryRunDto
    {
        public int ExecutionId { get; set; }

        public string ExecutionDisplayId { get; set; } = string.Empty;

        public int ExecutionTypeId { get; set; }

        public string ExecutionTypeName { get; set; } = string.Empty;

        public int EntityId { get; set; }

        public string ExecutionStatus { get; set; } = string.Empty;

        public string? Browser { get; set; }

        public string Trigger { get; set; } = string.Empty;

        public string ExecutedBy { get; set; } = string.Empty;

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public decimal? DurationSeconds { get; set; }

        public string DurationDisplay { get; set; } = string.Empty;
    }

    public class ExecutionHistoryTestSuiteDto
    {
        public int ExecutionTestSuiteId { get; set; }

        public int ExecutionId { get; set; }

        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public int TestCaseCount { get; set; }

        public int PassedCount { get; set; }

        public int FailedCount { get; set; }
    }

    public class ExecutionHistoryTestCaseDto
    {
        public int ExecutionTestCaseId { get; set; }

        public int ExecutionId { get; set; }

        public int? ExecutionTestSuiteId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; } = string.Empty;

        public string? TestCaseDescription { get; set; }

        public int? ReleaseWorkflowStepId { get; set; }

        public string? WorkflowStepName { get; set; }

        public int? WorkflowStepOrder { get; set; }

        public int? ExecutionStatusId { get; set; }

        public string ExecutionStatus { get; set; } = string.Empty;

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public decimal? DurationSeconds { get; set; }

        public string? ErrorMessage { get; set; }

        public int? ExecutionResultId { get; set; }
    }
}