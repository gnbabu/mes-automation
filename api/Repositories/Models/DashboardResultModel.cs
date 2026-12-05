namespace AutomationAPI.Repositories.Models
{
    public class DashboardResult
    {
        public int TestCaseAssignmentId { get; set; }
        public int? ExecutionId { get; set; }

        public int ReleaseId { get; set; }

        public int EnvironmentId { get; set; }

        public Guid? AssignedUserId { get; set; }

        public int? TestCaseId { get; set; }

        public string? TestCaseName { get; set; }

        public string? TestCaseDescription { get; set; }

        public string? EnvironmentName { get; set; }

        public string? Priority { get; set; }

        public string? AssignmentStatus { get; set; }

        public string? AssignedUserName { get; set; }

        public DateTime? StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        public decimal? DurationSeconds { get; set; }

        public string? ErrorMessage { get; set; }

        public bool HasLogs { get; set; }

        public bool HasScreenshots { get; set; }

    }
}