namespace AutomationAPI.Repositories.Models
{
    public class CreateExecutionRequest
    {
        public int ExecutionTypeId { get; set; }

        public int EntityId { get; set; }

        public int? ParentExecutionId { get; set; }

        public int ExecutionStatusId { get; set; }

        public int ExecutionModeId { get; set; }

        public int? EnvironmentId { get; set; }

        public string? Browser { get; set; }

        public DateTime? ScheduledDateTime { get; set; }

        public Guid? RequestedBy { get; set; }

        public Guid CreatedBy { get; set; }
    }
}