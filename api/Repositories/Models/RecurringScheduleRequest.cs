namespace AutomationAPI.Repositories.Models
{
    public class RecurringScheduleRequest
    {
        public int ExecutionTypeId { get; set; }

        public List<int> TargetIds { get; set; } = [];

        public int EnvironmentId { get; set; }

        public string RecurrenceType { get; set; } = string.Empty;

        public string? DaysOfWeek { get; set; }

        public int? DayOfMonth { get; set; }

        public int? IntervalValue { get; set; }

        public int? IntervalUnitId { get; set; }

        public TimeSpan TimeOfDay { get; set; }

        public string Browser { get; set; } = string.Empty;

        public DateTime? EndDate { get; set; }

        public string? Notes { get; set; }

        public bool NotifyOnFailure { get; set; }

        public bool NotifyOnCompletion { get; set; }

        public bool NotifyOnStart { get; set; }
    }
}
