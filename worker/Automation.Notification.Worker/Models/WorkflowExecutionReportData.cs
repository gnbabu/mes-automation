namespace Automation.Notification.Worker.Models
{
    public sealed class WorkflowExecutionReportData
    {
        public List<WorkflowExecutionRow> Executions { get; set; } = new();

        public List<WorkflowExecutionResultRow> Results { get; set; } = new();

        public List<WorkflowExecutionLogRow> Logs { get; set; } = new();
    }

    public sealed class WorkflowExecutionRow
    {
        public int ExecutionId { get; set; }
        public int? ParentExecutionId { get; set; }
        public int ExecutionTypeId { get; set; }
        public string ExecutionTypeName { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public int ExecutionStatusId { get; set; }
        public string ExecutionStatusName { get; set; } = string.Empty;
        public string? ExecutionName { get; set; }
        public DateTime? StartedDateTime { get; set; }
        public DateTime? CompletedDateTime { get; set; }
        public int ExecutionLevel { get; set; }

        public Guid CreatedBy { get; set; }
    }

    public sealed class WorkflowExecutionResultRow
    {
        public int ExecutionResultId { get; set; }
        public int ExecutionId { get; set; }
        public int ExecutionStatusId { get; set; }
        public string ExecutionStatusName { get; set; } = string.Empty;
        public decimal? DurationSeconds { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public sealed class WorkflowExecutionLogRow
    {
        public long TestCaseExecutionLogId { get; set; }
        public int ExecutionId { get; set; }
        public int TestCaseAssignmentId { get; set; }
        public string StepName { get; set; } = string.Empty;
        public string LogMessage { get; set; } = string.Empty;
        public string LogLevel { get; set; } = string.Empty;
        public string ExecutionStatus { get; set; } = string.Empty;
        public int? ScreenshotId { get; set; }
        public string? ErrorStackTrace { get; set; }
        public DateTime CreatedOn { get; set; }
    }
}