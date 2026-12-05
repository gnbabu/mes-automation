namespace AutomationAPI.Repositories.Models
{
    public class DashboardExecutionDetails
    {
        public DateTime? StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        public string ExecutionDuration { get; set; } =
            string.Empty;

        public int TestersInvolved { get; set; }

        public string AverageTestDuration { get; set; } =
            string.Empty;
    }
}
