namespace Automation.Schedule.Worker.Models
{
    public class ExecutionSchedule
    {
        public int ExecutionScheduleId { get; set; }

        public int ExecutionTypeId { get; set; }

        public int EntityId { get; set; }

        public int ScheduleTypeId { get; set; }

        public int? EnvironmentId { get; set; }

        public string? Browser { get; set; }

        public DateTime StartDateTime { get; set; }

        public DateTime? EndDateTime { get; set; }

        public DateTime? LastRunDateTime { get; set; }

        public DateTime NextRunDateTime { get; set; }

        public bool IsActive { get; set; }

        public Guid CreatedBy { get; set; }

        public string? Notes { get; set; }

        public bool NotifyOnFailure { get; set; }

        public bool NotifyOnCompletion { get; set; }

        public bool NotifyOnStart { get; set; }

        public int? IntervalValue { get; set; }

        public int? IntervalUnitId { get; set; }

        public string? IntervalUnitName { get; set; }

        public string? DaysOfWeek { get; set; }

        public int? DayOfMonth { get; set; }

        public TimeSpan? TimeOfDay { get; set; }
    }
}