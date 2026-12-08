namespace AutomationAPI.Repositories.Models
{
    public class ExecutionHistoryByTypePageDto
    {
        public ExecutionHistoryEntityDto Entity { get; set; } = new();

        public ExecutionHistoryStatsDto Stats { get; set; } = new();

        public List<TestCaseExecutionHistoryItemDto> Executions { get; set; } = new();

        public int TotalRecords { get; set; }

        public int PageNumber { get; set; }

        public int PageSize { get; set; }
    }

    public class ExecutionHistoryEntityDto
    {
        public int ExecutionTypeId { get; set; }

        public int EntityId { get; set; }

        public string EntityName { get; set; } = string.Empty;

        public string EntityVersion { get; set; } = string.Empty;

        public int? EnvironmentId { get; set; }

        public int? TestCaseId { get; set; }

        public string? TestCaseDescription { get; set; }

        public int? ReleaseId { get; set; }

        public string? ReleaseName { get; set; }

        public string? EnvironmentName { get; set; }
    }
}