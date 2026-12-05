namespace AutomationAPI.Repositories.Models
{
    public class DashboardExecutionOverview
    {
        public int TotalTests { get; set; }

        public int PassedTests { get; set; }

        public int FailedTests { get; set; }

        public int SkippedTests { get; set; }

        public int RunningTests { get; set; }

        public decimal PassedPercentage { get; set; }

        public decimal FailedPercentage { get; set; }

        public decimal SkippedPercentage { get; set; }

        public decimal RunningPercentage { get; set; }
        public int NotStartedTests { get; set; }

        public decimal NotStartedPercentage { get; set; }
    }
}
