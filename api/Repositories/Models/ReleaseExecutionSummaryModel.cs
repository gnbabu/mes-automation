namespace AutomationAPI.Repositories.Models
{
    public class ReleaseExecutionSummaryModel
    {
        public int TotalAssigned { get; set; }

        public int PendingExecution { get; set; }

        public int Completed { get; set; }
    }
}
