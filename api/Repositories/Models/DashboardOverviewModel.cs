namespace AutomationAPI.Repositories.Models
{
    public class DashboardOverview
    {
        public int PassedCount { get; set; }

        public int FailedCount { get; set; }

        public int RunningCount { get; set; }

        public int SkippedCount { get; set; }
    }
}