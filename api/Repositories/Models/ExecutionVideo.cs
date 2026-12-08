namespace AutomationAPI.Repositories.Models
{
    public class ExecutionVideo
    {
        public int ExecutionVideoId { get; set; }

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int LoginUserId { get; set; }

        public long? TestCaseExecutionLogId { get; set; }

        public string? Caption { get; set; }

        public int DocumentId { get; set; }

        public bool IsActive { get; set; } = true;

        public Guid? CreatedBy { get; set; }
    }
}