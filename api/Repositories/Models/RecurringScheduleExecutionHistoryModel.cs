namespace AutomationAPI.Repositories.Models
{
    public class RecurringScheduleExecutionHistoryModel
    {
        public int ExecutionId { get; set; }

        public int ExecutionScheduleId { get; set; }

        public int ExecutionTypeId { get; set; }

        public string ExecutionTypeName { get; set; } =
            string.Empty;

        public int EntityId { get; set; }

        public string? EntityName { get; set; }

        public int ExecutionStatusId { get; set; }

        public string ExecutionStatusName { get; set; } =
            string.Empty;

        public int ExecutionModeId { get; set; }

        public string ExecutionModeName { get; set; } =
            string.Empty;

        public int? EnvironmentId { get; set; }

        public string? EnvironmentName { get; set; }

        public string? Browser { get; set; }

        public DateTime? ScheduledDateTime { get; set; }

        public DateTime? StartedDateTime { get; set; }

        public DateTime? CompletedDateTime { get; set; }

        public DateTime CreatedDateTime { get; set; }
    }
}