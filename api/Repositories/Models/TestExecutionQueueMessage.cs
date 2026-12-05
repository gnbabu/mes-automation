namespace AutomationAPI.Repositories.Models
{
    public class TestExecutionQueueMessage
    {
        public int ExecutionId { get; set; }

        public int ReleaseId { get; set; }

        public int TestCaseId { get; set; }

        public string ExecutionType { get; set; } = string.Empty;

        public Guid UserGuid { get; set; }

        public DateTime QueuedOnUtc { get; set; }
    }
}