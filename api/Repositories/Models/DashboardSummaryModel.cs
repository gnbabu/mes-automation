namespace AutomationAPI.Repositories.Models
{
    public class DashboardSummary
    {
        public int TotalTests { get; set; }

        public int PassedTests { get; set; }

        public int FailedTests { get; set; }

        public int RunningSkippedTests { get; set; }

        public decimal TotalTestsChangePercent { get; set; }

        public decimal PassedChangePercent { get; set; }

        public decimal FailedChangePercent { get; set; }

        public decimal RunningSkippedChangePercent { get; set; }

        public string? ReleaseName { get; set; }

        public string? ReleaseVersion { get; set; }

        public string? ReleaseLifecycle { get; set; }
    }
}