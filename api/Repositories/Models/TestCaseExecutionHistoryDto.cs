namespace AutomationAPI.Repositories.Models;

public class TestCaseExecutionHistoryPageDto
{
    public ExecutionHistoryAssignmentDto Assignment { get; set; } = new();

    public ExecutionHistoryStatsDto Stats { get; set; } = new();

    public List<TestCaseExecutionHistoryItemDto> Executions { get; set; } = [];
}

public class ExecutionHistoryAssignmentDto
{
    public int TestCaseAssignmentId { get; set; }

    public int TestCaseId { get; set; }

    public string TestCaseName { get; set; } = string.Empty;

    public string? TestCaseDescription { get; set; }

    public int EnvironmentId { get; set; }

    public string EnvironmentName { get; set; } = string.Empty;

    public int ReleaseId { get; set; }

    public string ReleaseName { get; set; } = string.Empty;

    public string? ReleaseVersion { get; set; }
}

public class ExecutionHistoryStatsDto
{
    public int TotalRuns { get; set; }

    public int Passed { get; set; }

    public int Failed { get; set; }

    public int Running { get; set; }
}

public class TestCaseExecutionHistoryItemDto
{
    public int ExecutionId { get; set; }

    public string ExecutionDisplayId { get; set; } = string.Empty;

    public int TestCaseAssignmentId { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? Browser { get; set; }

    public string? EnvironmentName { get; set; }

    public string Trigger { get; set; } = string.Empty;

    public string ExecutedBy { get; set; } = string.Empty;

    public decimal? DurationSeconds { get; set; }

    public string DurationDisplay { get; set; } = string.Empty;

    public string ExecutionStatus { get; set; } = string.Empty;

    public bool HasLogs { get; set; }

    public bool HasScreenshots { get; set; }

    public int ScreenshotCount { get; set; }
}

public class TestCaseExecutionDetailsDto
{
    public int ExecutionId { get; set; }

    public string ExecutionDisplayId { get; set; } = string.Empty;

    public string ExecutionStatus { get; set; } = string.Empty;

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? Browser { get; set; }

    public string Trigger { get; set; } = string.Empty;

    public string ExecutedBy { get; set; } = string.Empty;

    public decimal? DurationSeconds { get; set; }

    public string DurationDisplay { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }

    public List<ExecutionHistoryStepLogDto> StepLogs { get; set; } = [];

    public List<ExecutionHistoryScreenshotDto> Screenshots { get; set; } = [];
}

public class ExecutionHistoryStepLogDto
{
    public long TestCaseExecutionLogId { get; set; }

    public int ExecutionId { get; set; }

    public int? StepNumber { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? LogLevel { get; set; }

    public string? ExecutionStatus { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public decimal? DurationSeconds { get; set; }

    public string? DurationDisplay { get; set; }

    public string? ErrorMessage { get; set; }

    public bool HasScreenshot { get; set; }

    public int? ScreenshotId { get; set; }
}

public class ExecutionHistoryScreenshotDto
{
    public int ExecutionScreenshotId { get; set; }

    public int ExecutionId { get; set; }

    public long? TestCaseExecutionLogId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public DateTime? CapturedAt { get; set; }

    public string? StepDescription { get; set; }

    public string? DownloadUrl { get; set; }
}