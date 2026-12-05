
namespace Automation.Execution.Worker.Models
{
    public class Execution
    {
        public int ExecutionId { get; set; }

        public ExecutionType ExecutionTypeId { get; set; }

        public string ExecutionTypeName { get; set; } =
            string.Empty;

        public int EntityId { get; set; }

        public int? ParentExecutionId { get; set; }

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

        public Guid? RequestedBy { get; set; }

        public DateTime CreatedDateTime { get; set; }

        public Guid CreatedBy { get; set; }

        public DateTime? ModifiedDateTime { get; set; }

        public Guid? ModifiedBy { get; set; }

        public bool IsExpanded { get; set; }

        /*
         * Populated on the root execution when generated
         * by a recurring schedule.
         *
         * Child executions use ParentExecutionId for lineage.
         */
        public int? ExecutionScheduleId { get; set; }
    }

    public enum ExecutionType
    {
        Release = 1,
        TestSuite = 2,
        TestCase = 3
    }
}